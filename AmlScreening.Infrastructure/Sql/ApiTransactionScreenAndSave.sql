-- Deploy to the database configured as AMLDatabase.
-- Exact full-name OFAC screening returns preliminary matches for review.
CREATE OR ALTER PROCEDURE dbo.spa_ApiTransaction_ScreenAndSave
(
    @ApiUsername NVARCHAR(100),
    @TransactionReference NVARCHAR(100),
    @SenderName NVARCHAR(200),
    @ReceiverName NVARCHAR(200),
    @Amount DECIMAL(18,2),
    @Currency NVARCHAR(3),
    @SenderCountry NVARCHAR(100),
    @ReceiverCountry NVARCHAR(100),
    @SenderAgent NVARCHAR(100),
    @SenderDateOfBirth DATE = NULL,
    @ReceiverDateOfBirth DATE = NULL,
    @SenderAddress NVARCHAR(300) = NULL,
    @ReceiverAddress NVARCHAR(300) = NULL,
    @SenderIdentificationNumber NVARCHAR(100) = NULL,
    @PurposeOfRemittance NVARCHAR(200) = NULL
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    DECLARE
        @NowUtc DATETIME2(3) = SYSUTCDATETIME(),
        @BusinessDate DATE,
        @StartUtc DATETIME2(3),
        @EndUtc DATETIME2(3),
        @TransactionId BIGINT,
        @CreatedByUserId BIGINT,
        @PartnerId INT,
        @BranchId INT,
        @MatchingUsers INT = 0,
        @SingleLimit DECIMAL(18,2),
        @SenderLimit DECIMAL(18,2),
        @ReceiverLimit DECIMAL(18,2),
        @SenderDailyTotal DECIMAL(38,2),
        @ReceiverDailyTotal DECIMAL(38,2),
        @ReceiverDistinctSenders INT,
        @SenderTransactionCount BIGINT,
        @ReceiverTransactionCount BIGINT,
        @SingleTtrMatched BIT,
        @SenderDailyTtrMatched BIT,
        @ReceiverDailyTtrMatched BIT,
        @TtrMatched BIT,
        @PossibleStructuring BIT,
        @OfacMatched BIT,
        @OfacMatchCount INT,
        @OfacRecordCount BIGINT,
        @LockResult INT,
        @LockResource NVARCHAR(255),
        @Success BIT = 0,
        @ResponseCode VARCHAR(2) = '99',
        @Message NVARCHAR(300) = N'Transaction processing failed.',
        @ScreeningStatus NVARCHAR(30) = N'FAILED';

    SET @BusinessDate = CONVERT(DATE, DATEADD(MINUTE, 345, @NowUtc));
    SET @StartUtc = DATEADD(MINUTE, -345, CONVERT(DATETIME2(3), @BusinessDate));
    SET @EndUtc = DATEADD(DAY, 1, @StartUtc);

    SET @ApiUsername = NULLIF(LTRIM(RTRIM(@ApiUsername)), N'');
    SET @TransactionReference = NULLIF(LTRIM(RTRIM(@TransactionReference)), N'');
    SET @SenderName = NULLIF(LTRIM(RTRIM(@SenderName)), N'');
    SET @ReceiverName = NULLIF(LTRIM(RTRIM(@ReceiverName)), N'');
    SET @SenderCountry = NULLIF(LTRIM(RTRIM(@SenderCountry)), N'');
    SET @ReceiverCountry = NULLIF(LTRIM(RTRIM(@ReceiverCountry)), N'');
    SET @SenderAgent = NULLIF(LTRIM(RTRIM(@SenderAgent)), N'');
    SET @PurposeOfRemittance = NULLIF(LTRIM(RTRIM(@PurposeOfRemittance)), N'');
    SET @SenderIdentificationNumber = NULLIF(LTRIM(RTRIM(@SenderIdentificationNumber)), N'');
    SET @Currency = UPPER(NULLIF(LTRIM(RTRIM(@Currency)), N''));

    IF @ApiUsername IS NULL
    BEGIN
        SET @ResponseCode = '04';
        SET @Message = N'Invalid API authentication.';
    END
    ELSE IF @TransactionReference IS NULL
         OR @SenderName IS NULL OR @ReceiverName IS NULL
         OR @SenderCountry IS NULL OR @ReceiverCountry IS NULL
         OR @SenderAgent IS NULL OR @PurposeOfRemittance IS NULL
         OR @Amount IS NULL OR @Amount <= 0
         OR @Currency IS NULL OR @Currency <> N'NPR'

    BEGIN
        SET @ResponseCode = '01';
        SET @Message = N'Invalid transaction request.';
    END
    ELSE
    BEGIN
        BEGIN TRY
            BEGIN TRANSACTION;

            -- Resolve the caller and tenant from the authenticated client ID.
            SELECT
                @MatchingUsers = COUNT(*),
                @CreatedByUserId = MAX(u.UserId),
                @PartnerId = MAX(u.PartnerId),
                @BranchId = MAX(u.BranchId)
            FROM dbo.Users AS u WITH (UPDLOCK, HOLDLOCK)
            WHERE u.ApiUsername = @ApiUsername AND u.IsActive = 1
              AND EXISTS
              (
                  SELECT 1
                  FROM dbo.UserRoles AS ur
                  JOIN dbo.Roles AS r ON r.RoleId = ur.RoleId
                  WHERE ur.UserId = u.UserId
                    AND r.RoleName = 'API_USER' AND r.IsActive = 1
              );

            IF @MatchingUsers <> 1
               OR ISNULL(@CreatedByUserId, 0) <= 0
               OR ISNULL(@PartnerId, 0) <= 0
               OR ISNULL(@BranchId, 0) <= 0
            BEGIN
                SET @ResponseCode = '04';
                SET @Message = N'Invalid or inactive API user.';
            END
            ELSE
            BEGIN

                -- Acquired by all writers that participate in this TTR scheme.
                SET @LockResource = CONCAT(
                    N'Txn:', @PartnerId, N':',
                    CONVERT(CHAR(8), @BusinessDate, 112)
                );

                EXEC @LockResult = sys.sp_getapplock
                    @Resource = @LockResource,
                    @LockMode = 'Exclusive',
                    @LockOwner = 'Transaction',
                    @LockTimeout = 10000;

                IF @LockResult < 0
                BEGIN
                    SET @ResponseCode = '05';
                    SET @Message = N'Transaction processing is busy. Please retry.';
                END
                ELSE IF EXISTS
                (
                    SELECT 1
                    FROM dbo.Transactions WITH (UPDLOCK, HOLDLOCK)
                    WHERE PartnerId = @PartnerId
                      AND TransactionReference = @TransactionReference
                      AND DeleteFg = 'N'
                )
                BEGIN
                    SET @ResponseCode = '02';
                    SET @Message = N'Transaction reference already exists.';
                END
                ELSE
                BEGIN
                    ;WITH RankedRules AS
                    (
                        SELECT RuleCode, ThresholdAmount,
                               ROW_NUMBER() OVER (
                                  PARTITION BY RuleCode
                                  ORDER BY RuleVersion DESC, Id DESC
                               ) AS rn
                        FROM dbo.ComplianceRules
                        WHERE PartnerId = @PartnerId
                          AND RuleCode IN (
                              'TTR_SINGLE',
                              'TTR_SENDER_DAY',
                              'TTR_RECEIVER_DAY'
                          )
                          AND RuleType = 'AmountThreshold'
                          AND Currency = 'NPR'
                          AND ApprovalStatus = 'APPROVED'
                          AND IsActive = 1 AND DeleteFg = 'N'
                          AND ThresholdAmount > 0
                          AND EffectiveFrom <= @NowUtc
                          AND (EffectiveTo IS NULL OR EffectiveTo > @NowUtc)
                    )
                    SELECT
                        @SingleLimit = MAX(CASE WHEN RuleCode = 'TTR_SINGLE' THEN ThresholdAmount END),
                        @SenderLimit = MAX(CASE WHEN RuleCode = 'TTR_SENDER_DAY' THEN ThresholdAmount END),
                        @ReceiverLimit = MAX(CASE WHEN RuleCode = 'TTR_RECEIVER_DAY' THEN ThresholdAmount END)
                    FROM RankedRules WHERE rn = 1;

                    SELECT
                        @OfacRecordCount = COUNT_BIG(*),
                        @OfacMatchCount = COALESCE(SUM(
                            CASE WHEN UPPER(LTRIM(RTRIM(a.FullName))) = UPPER(@SenderName) THEN 1 ELSE 0 END
                            + CASE WHEN UPPER(LTRIM(RTRIM(a.FullName))) = UPPER(@ReceiverName) THEN 1 ELSE 0 END
                        ), 0)
                    FROM dbo.AmlRecords AS a
                    WHERE (a.SourceName = 'OFAC' OR a.RecordType = 'OFAC')
                      AND a.IsActive = 1 AND a.DeleteFg = 'N'
                      AND NULLIF(LTRIM(RTRIM(a.FullName)), N'') IS NOT NULL
                      AND ((a.PartnerId = @PartnerId AND a.BranchId = @BranchId)
                           OR a.IsGlobal = 1);

                    IF @SingleLimit IS NULL OR @SenderLimit IS NULL OR @ReceiverLimit IS NULL
                    BEGIN
                        SET @ResponseCode = '03';
                        SET @Message = N'Approved TTR rules are not configured.';
                    END
                    ELSE IF @OfacRecordCount = 0
                    BEGIN
                        SET @ResponseCode = '06';
                        SET @Message = N'OFAC screening data is unavailable.';
                    END
                    ELSE
                    BEGIN
                        INSERT INTO dbo.Transactions
                        (
                            PartnerId, BranchId, TransactionReference,
                            SenderName, ReceiverName, Amount, Currency,
                            SenderCountry, ReceiverCountry, SenderAgent,
                            SenderDateOfBirth, ReceiverDateOfBirth,
                            SenderAddress, ReceiverAddress,
                            SenderIdentificationNumber, TransactionDate,
                            Status, ScreeningStatus, TtrMatched, OfacMatched,
                            CreatedByUserId, CreatedDate, DeleteFg,
                            PurposeOfRemittance
                        )
                        VALUES
                        (
                            @PartnerId, @BranchId, @TransactionReference,
                            @SenderName, @ReceiverName, @Amount, @Currency,
                            @SenderCountry, @ReceiverCountry, @SenderAgent,
                            @SenderDateOfBirth, @ReceiverDateOfBirth,
                            @SenderAddress, @ReceiverAddress,
                            @SenderIdentificationNumber, @NowUtc,
                            N'RECEIVED', N'PENDING', 0, 0,
                            @CreatedByUserId, @NowUtc, 'N',
                            @PurposeOfRemittance
                        );

                        SET @TransactionId = CONVERT(BIGINT, SCOPE_IDENTITY());

                        -- Prototype aggregation by name, NOT unique customer ID.
                        SELECT @SenderDailyTotal = ISNULL(SUM(Amount), 0),
                               @SenderTransactionCount = COUNT_BIG(*)
                        FROM dbo.Transactions
                        WHERE PartnerId = @PartnerId
                          AND Currency = 'NPR' AND DeleteFg = 'N'
                          AND TransactionDate >= @StartUtc
                          AND TransactionDate < @EndUtc
                          AND UPPER(LTRIM(RTRIM(SenderName))) = UPPER(@SenderName);

                        SELECT
                            @ReceiverDailyTotal = ISNULL(SUM(Amount), 0),
                            @ReceiverTransactionCount = COUNT_BIG(*),
                            @ReceiverDistinctSenders = COUNT(DISTINCT UPPER(LTRIM(RTRIM(SenderName))))
                        FROM dbo.Transactions
                        WHERE PartnerId = @PartnerId
                          AND Currency = 'NPR' AND DeleteFg = 'N'
                          AND TransactionDate >= @StartUtc
                          AND TransactionDate < @EndUtc
                          AND UPPER(LTRIM(RTRIM(ReceiverName))) = UPPER(@ReceiverName);

                        SET @SingleTtrMatched = IIF(@Amount >= @SingleLimit, 1, 0);
                        SET @SenderDailyTtrMatched = IIF(@SenderTransactionCount >= 2 AND @SenderDailyTotal >= @SenderLimit, 1, 0);
                        SET @ReceiverDailyTtrMatched = IIF(@ReceiverTransactionCount >= 2 AND @ReceiverDailyTotal >= @ReceiverLimit, 1, 0);
                        SET @TtrMatched = IIF(
                            @SingleTtrMatched = 1 OR @SenderDailyTtrMatched = 1 OR @ReceiverDailyTtrMatched = 1,
                            1, 0);
                        SET @PossibleStructuring = IIF(
                            @ReceiverDailyTtrMatched = 1 AND @ReceiverDistinctSenders >= 2,
                            1, 0);

                        SET @OfacMatched = IIF(@OfacMatchCount > 0, 1, 0);
                        SET @ScreeningStatus = IIF(
                            @TtrMatched = 1 OR @PossibleStructuring = 1 OR @OfacMatched = 1,
                            N'REVIEW_REQUIRED', N'PRELIMINARY_COMPLETE');

                        UPDATE dbo.Transactions
                        SET TtrMatched = @TtrMatched,
                            OfacMatched = @OfacMatched,
                            Status = IIF(@ScreeningStatus = N'REVIEW_REQUIRED', N'HOLD', N'RECEIVED'),
                            ScreeningStatus = @ScreeningStatus
                        WHERE Id = @TransactionId AND PartnerId = @PartnerId;

                        SET @Success = 1;
                        SET @ResponseCode = '00';
                        SET @Message = N'Transaction screened and saved successfully.';
                    END;
                END;
            END;

            IF @Success = 1
                COMMIT TRANSACTION;
            ELSE IF XACT_STATE() <> 0
                ROLLBACK TRANSACTION;
        END TRY
        BEGIN CATCH
            IF XACT_STATE() <> 0
                ROLLBACK TRANSACTION;

            SET @Success = 0;
            SET @ScreeningStatus = N'FAILED';
            SET @ResponseCode = IIF(ERROR_NUMBER() IN (2601, 2627), '02', '99');
            SET @Message = IIF(ERROR_NUMBER() IN (2601, 2627),
                N'Transaction reference already exists.',
                N'Transaction processing failed.');

            -- Unexpected errors should be written to your server-side error log.
            -- Do not return ERROR_MESSAGE() to the external API caller.
        END CATCH;
    END;

    -- A SINGLE result shape for success and all failure paths.
    SELECT
        @Success AS Success,
        @ResponseCode AS ResponseCode,
        @Message AS Message,
        @TransactionReference AS TransactionReference,
        @BusinessDate AS BusinessDate,
        CASE WHEN @Success = 1 THEN @Amount END AS Amount,
        CASE WHEN @Success = 1 THEN @SenderDailyTotal END AS SenderDailyTotal,
        CASE WHEN @Success = 1 THEN @ReceiverDailyTotal END AS ReceiverDailyTotal,
        CASE WHEN @Success = 1 THEN @ReceiverDistinctSenders END AS ReceiverDistinctSenders,
        CASE WHEN @Success = 1 THEN @SingleTtrMatched END AS SingleTtrMatched,
        CASE WHEN @Success = 1 THEN @SenderDailyTtrMatched END AS SenderDailyTtrMatched,
        CASE WHEN @Success = 1 THEN @ReceiverDailyTtrMatched END AS ReceiverDailyTtrMatched,
        CASE WHEN @Success = 1 THEN @TtrMatched END AS TtrMatched,
        CASE WHEN @Success = 1 THEN @PossibleStructuring END AS PossibleStructuring,
        CASE WHEN @Success = 1 THEN @OfacMatched END AS OfacMatched,
        CASE WHEN @Success = 1 THEN @OfacMatchCount END AS OfacMatchCount,
        @ScreeningStatus AS ScreeningStatus;
END;
GO
