using AmlScreening.Application.Interface;
using AmlScreening.Domain.Common;
using AmlScreening.Domain.Entities;
using AmlScreening.Domain.Entities.Compliance;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace AmlScreening.Infrastructure.Data;

public sealed class AmlScreeningDbContext : DbContext
{
    private readonly ICurrentUserContext _currentUser;
    public AmlScreeningDbContext(DbContextOptions<AmlScreeningDbContext> options, ICurrentUserContext currentUser) : base(options)
    {
        _currentUser = currentUser;
    }


    // =========================================================
    // CURRENT PARTNER
    // =========================================================

    public int CurrentPartnerId =>
        _currentUser.IsAuthenticated
        &&
        _currentUser.UserId > 0
        &&
        _currentUser.PartnerId > 0

            ? _currentUser.PartnerId

            : -1;

    public bool CurrentUserIsAdmin =>
    _currentUser.IsAuthenticated &&
    _currentUser.UserId > 0 &&
    _currentUser.IsAdmin;

    // AML
    public DbSet<AmlRecord> AmlRecords => Set<AmlRecord>();
    public DbSet<AmlWatchlistSource> AmlWatchlistSources => Set<AmlWatchlistSource>();
    public DbSet<KycMatchSetting> KycMatchSettings => Set<KycMatchSetting>();
    public DbSet<CountryList> CountryLists => Set<CountryList>();
    public DbSet<CustomerKycScreeningLog> CustomerKycScreeningLogs => Set<CustomerKycScreeningLog>();

    // COMPLIANCE / WORKFLOW
    public DbSet<ComplianceRule> ComplianceRules => Set<ComplianceRule>();
    public DbSet<Customer> Customers => Set<Customer>();
    public DbSet<AmlTransaction> Transactions => Set<AmlTransaction>();
    public DbSet<ScreeningMatch> ScreeningMatches => Set<ScreeningMatch>();
    public DbSet<RiskAssessment> RiskAssessments => Set<RiskAssessment>();
    public DbSet<AmlDecision> AmlDecisions => Set<AmlDecision>();
    public DbSet<ComplianceAlert> ComplianceAlerts => Set<ComplianceAlert>();
    public DbSet<ComplianceCase> ComplianceCases => Set<ComplianceCase>();

    // RISK SCORING
    public DbSet<RiskFactor> RiskFactors => Set<RiskFactor>();
    public DbSet<RiskFactorRule> RiskFactorRules => Set<RiskFactorRule>();
    public DbSet<RiskBand> RiskBands => Set<RiskBand>();
    public DbSet<RiskModel> RiskModels => Set<RiskModel>();
    public DbSet<RiskAssessmentFactor> RiskAssessmentFactors => Set<RiskAssessmentFactor>();

    // AUDIT
    public DbSet<AuditLog> AuditLogs => Set<AuditLog>();

    // MODEL
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigureAmlWatchlistSource(modelBuilder);

        ConfigureAmlRecord(modelBuilder);

        ConfigureCountryList(modelBuilder);

        ConfigureCustomerKyc(modelBuilder);

        ConfigureKycMatchSettings(modelBuilder);

        ConfigureComplianceRule(modelBuilder);

        ConfigureWorkflow(modelBuilder);

        ConfigureRiskScoring(modelBuilder);

        ConfigureAuditLog(modelBuilder);
    }


    // AML WATCHLIST SOURCES

    private static void ConfigureAmlWatchlistSource(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AmlWatchlistSource>(entity =>
        {
            entity.ToTable("AmlWatchlistSources","dbo");


            // Primary key

            entity.HasKey(x => x.SourceId).HasName("PK_AmlWatchlistSources");

            entity.Property(x => x.SourceId).ValueGeneratedOnAdd();

            // Source information

            entity.Property(x => x.SourceCode)
                .HasMaxLength(50)
                .IsUnicode(false)
                .IsRequired();


            entity.Property(x => x.SourceName)
                .HasMaxLength(150)
                .IsRequired();


            entity.Property(x => x.Description)
                .HasMaxLength(500);


            // Ownership

            entity.Property(x => x.SourceOwner)
                .HasMaxLength(10)
                .IsUnicode(false)
                .IsRequired();


            entity.Property(x => x.IsGlobal)
                .IsRequired();


            // Import configuration

            entity.Property(x => x.ImportMode)
                .HasMaxLength(15)
                .IsUnicode(false)
                .IsRequired();


            // Status

            entity.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);


            entity.Property(x => x.DisplayOrder)
                .IsRequired()
                .HasDefaultValue(100);


            // Audit

            entity.Property(x => x.CreatedDate)
                .HasColumnType("datetime2(3)")
                .HasDefaultValueSql("SYSUTCDATETIME()");


            entity.Property(x => x.CreatedBy)
                .HasMaxLength(100)
                .IsRequired();


            entity.Property(x => x.UpdatedDate)
                .HasColumnType("datetime2(3)");


            entity.Property(x => x.UpdatedBy)
                .HasMaxLength(100);


            // Concurrency

            entity.Property(x => x.RowVersion)
                .IsRowVersion()
                .IsConcurrencyToken();


            // Unique source identification

            entity.HasAlternateKey(x => x.SourceCode)
                .HasName(
                    "UQ_AmlWatchlistSources_SourceCode");


            // Composite ownership key

            entity.HasAlternateKey(x => new
            {
                x.SourceId,
                x.IsGlobal
            })
            .HasName(
                "UQ_AmlWatchlistSources_SourceId_IsGlobal");
        });
    }

    // AML RECORD
    private void ConfigureAmlRecord(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AmlRecord>(entity =>
        {
            entity.ToTable("AmlRecords", "dbo", table =>
            {
                table.UseSqlOutputClause(false);
            });

            entity.HasKey(x => x.Id);

            entity.Property(x => x.PartnerId)
                .IsRequired();

            entity.Property(x => x.BranchId)
                .IsRequired();

            entity.Property(x => x.RecordType)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.FullName)
                .HasMaxLength(200)
                .IsRequired();

            entity.Property(x => x.Gender)
              .HasMaxLength(20);

            entity.Property(x => x.Country)
                .HasMaxLength(300);

            entity.Property(x => x.Nationality)
                .HasMaxLength(100);

            entity.Property(x => x.ReferenceNo)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.SourceName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(x => x.NormalizedName)
                .HasMaxLength(250);

            entity.Property(x => x.NamePrefix)
                .HasMaxLength(10);

            entity.Property(x => x.PhotoContentType)
                .HasMaxLength(100);

            entity.Property(x => x.IsGlobal)
                .IsRequired()
                .HasDefaultValue(false);

            //watchlist source
            entity.Property(x => x.SourceId).IsRequired(false);
            //composite source ownership relationship
            entity.HasOne(x => x.WatchlistSource).WithMany(x => x.AmlRecords).HasForeignKey(x => new
            {
                x.SourceId,
                x.IsGlobal
            }).HasPrincipalKey(x => new
            {
                x.SourceId,
                x.IsGlobal
            }).OnDelete(DeleteBehavior.NoAction).HasConstraintName("FK_AmlRecords_Source_Ownership");


            entity.Property(x => x.Aliases)
               .HasMaxLength(1000);


            entity.Property(x => x.Occupation)
                .HasMaxLength(500);


            entity.Property(x => x.Position)
               .HasMaxLength(500);


            entity.Property(x => x.PoliticalParties)
               .HasMaxLength(500);
            entity.Property(x => x.SocialMediaLinks);
            entity.Property(x => x.Description);


            ConfigureCommonFields(entity);

            // A global source reference is shared across partners.
            entity.HasIndex(x => new
            {
                x.SourceName,
                x.ReferenceNo
            })
                .IsUnique()
                .HasDatabaseName("UX_AmlRecords_Global_Source_Reference")
                .HasFilter("[IsGlobal] = 1 AND [DeleteFg] = 'N'");

            // Private references are unique within their owning partner.
            entity.HasIndex(x => new
            {
                x.PartnerId,
                x.SourceName,
                x.ReferenceNo
            })
                .IsUnique()
                .HasDatabaseName("UX_AmlRecords_Partner_Source_Reference")
                .HasFilter("[IsGlobal] = 0 AND [DeleteFg] = 'N'");

            entity.HasIndex(x => new
            {
                x.PartnerId,
                x.CreatedDate
            })
                .HasDatabaseName("IX_AmlRecords_Partner_CreatedDate");

            entity.HasIndex(x => new
            {
                x.PartnerId,
                x.NormalizedName
            })
                .HasDatabaseName("IX_AmlRecords_Partner_NormalizedName");

            entity.HasIndex(x => new
            {
                x.SourceName,
                x.NormalizedName
            })
                .HasDatabaseName("IX_AmlRecords_Source_NormalizedName");

            entity.HasQueryFilter(
                "SoftDeleteFilter",
                x => x.DeleteFg == "N");

            // PartnerId and BranchId are never used as global flags.
            // All branches/users within a partner share private records.
            entity.HasQueryFilter(
                "PartnerFilter",
                x => CurrentPartnerId > 0 &&
                     (

                         x.IsGlobal ||
                         x.PartnerId == CurrentPartnerId
                     ));
        });
    }
    private void ConfigureCountryList(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CountryList>(entity =>
{
    entity.ToTable(
        "CountryList",
        "dbo");

    entity.HasKey(x =>
        x.Id);

    entity.Property(x =>
            x.CountryName)
        .HasMaxLength(150)
        .IsRequired();

    entity.Property(x =>
            x.Iso2)
        .HasMaxLength(2)
        .IsRequired();

    entity.Property(x =>
            x.Iso3)
        .HasMaxLength(3)
        .IsRequired();

    entity.Property(x =>
            x.Nationality)
        .HasMaxLength(150);

    entity.HasIndex(x =>
            x.CountryName)
        .IsUnique();

    entity.HasIndex(x =>
            x.Iso2)
        .IsUnique();

    entity.HasIndex(x =>
            x.Iso3)
        .IsUnique();
});
    }
    private static void ConfigureCustomerKyc(
    ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<CustomerKycScreeningLog>(
            entity =>
            {
                entity.ToTable(
                    "CustomerKycScreeningLogs",
                    "dbo");


                entity.HasKey(x =>
                    x.Id);


                entity.Property(x =>
                        x.Username)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(x =>
                        x.ScreeningType)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(x =>
                        x.HighestMatchPercent)
                    .HasPrecision(5, 2);


                entity.Property(x =>
                        x.RiskScore)
                    .HasPrecision(9, 2);


                entity.Property(x =>
                        x.RiskLevel)
                    .HasMaxLength(20);


                entity.Property(x =>
                        x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.FullName)
    .HasMaxLength(500);

                entity.Property(x => x.Country)
                    .HasMaxLength(100);

                entity.Property(x => x.Gender)
                    .HasMaxLength(20);

                entity.Property(x => x.Occupation)
                    .HasMaxLength(150);

                entity.Property(x => x.SourceOfFunds)
                    .HasMaxLength(150);

                entity.Property(x => x.MatchedName)
                    .HasMaxLength(200);

                entity.Property(x => x.Status)
                    .HasMaxLength(20)
                    .IsRequired();

                entity.Property(x => x.ApprovedBy)
                    .HasMaxLength(100);

                entity.Property(x => x.ApprovalRemarks)
                    .HasMaxLength(500);
                entity.Property(x => x.RejectedBy)
                   .HasMaxLength(100);
                entity.Property(x => x.RejectedRemarks)
                   .HasMaxLength(500);
                entity.Property(x => x.MatchedName)
                                .HasMaxLength(200);

                entity.Property(x => x.NameMatchPercent)
                    .HasPrecision(5, 2);
                entity.Property(x => x.RowVersion)
    .IsRowVersion()
    .IsConcurrencyToken();

                entity.HasIndex(x =>
                        new
                        {
                            x.PartnerId,
                            x.CreatedDate
                        })
                    .HasDatabaseName(
                        "IX_KycLog_Partner_Date");


                entity.HasIndex(x =>
                        new
                        {
                            x.UserId,
                            x.CreatedDate
                        })
                    .HasDatabaseName(
                        "IX_KycLog_User_Date");
            });
    }


    private static void ConfigureKycMatchSettings(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<KycMatchSetting>(
            entity =>
            {
                entity.ToTable(
                    "KycMatchSettings",
                    "dbo");


                entity.HasKey(x =>
                    x.Id);


                entity.Property(x =>
                        x.NameWeight)
                    .HasPrecision(5, 2);


                entity.Property(x =>
                        x.DateOfBirthWeight)
                    .HasPrecision(5, 2);


                entity.Property(x =>
                        x.CountryWeight)
                    .HasPrecision(5, 2);


                entity.Property(x =>
                        x.GenderWeight)
                    .HasPrecision(5, 2);


                entity.Property(x =>
                        x.ReviewThreshold)
                    .HasPrecision(5, 2);


                entity.Property(x =>
                        x.StrongMatchThreshold)
                    .HasPrecision(5, 2);
            });
    }

    // =========================================================
    // COMPLIANCE RULE
    // =========================================================

    private void ConfigureComplianceRule(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<ComplianceRule>(
            entity =>
            {
                entity.ToTable(
                    "ComplianceRules",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.RuleCode)
                    .HasMaxLength(50)
                    .IsRequired();


                entity.Property(
                        x => x.RuleName)
                    .HasMaxLength(150)
                    .IsRequired();


                entity.Property(
                        x => x.RuleType)
                    .HasMaxLength(50)
                    .IsRequired();


                entity.Property(
                        x => x.Currency)
                    .HasMaxLength(3);


                entity.Property(
                        x => x.ThresholdAmount)
                    .HasPrecision(18, 2);


                entity.Property(
                        x => x.Action)
                    .HasMaxLength(20)
                    .IsRequired();


                entity.Property(
                        x => x.ApprovalStatus)
                    .HasMaxLength(20)
                    .IsRequired();


                entity.Property(
                        x => x.ApprovedBy)
                    .HasMaxLength(100);
                entity.Property(x => x.CheckerRemarks).HasMaxLength(1000).IsRequired(false);
                entity.Property(x => x.ReviewedByUserId).IsRequired(false);
                entity.Property(x => x.ReviewedBy).HasMaxLength(256).IsRequired(false);
                entity.Property(x => x.ReviewedDate).HasColumnType("datetime2(3)").IsRequired(false);


                /*
                 * One RuleCode can have
                 * multiple versions.
                 */

                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.RuleCode,
                            x.RuleVersion
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_ComplianceRules_Partner_Rule_Version")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });
    }


    // =========================================================
    // CUSTOMER / TRANSACTION / SCREENING
    // =========================================================

    private void ConfigureWorkflow(
        ModelBuilder modelBuilder)
    {
        // -----------------------------------------------------
        // CUSTOMER
        // -----------------------------------------------------

        modelBuilder.Entity<Customer>(
            entity =>
            {
                entity.ToTable(
                    "Customers",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.CustomerReference
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_Customers_Partner_CustomerReference")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                entity.Property(
                        x => x.CustomerReference)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.FullName)
                    .HasMaxLength(200)
                    .IsRequired();


                entity.Property(
                        x => x.Country)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Nationality)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Occupation)
                    .HasMaxLength(150);


                entity.Property(
                        x => x.SourceOfFunds)
                    .HasMaxLength(150);


                entity.Property(
                        x => x.RiskLevel)
                    .HasMaxLength(20);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // AML TRANSACTION
        // -----------------------------------------------------

        modelBuilder.Entity<AmlTransaction>(
            entity =>
            {
                entity.ToTable(
                    "Transactions",
                    "dbo");


                entity.HasKey(
                    x => x.Id);

                entity.Property(x => x.Id).HasConversion(id => (long)id, id => checked((int)id)).HasColumnType("bigint").ValueGeneratedOnAdd();

                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.TransactionReference
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_Transactions_Partner_Reference")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                entity.Property(
                        x => x.TransactionReference)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.SenderName)
                    .HasMaxLength(200)
                    .IsRequired();


                entity.Property(
                        x => x.ReceiverName)
                    .HasMaxLength(200)
                    .IsRequired();


                entity.Property(
                        x => x.Amount)
                    .HasPrecision(18, 2);


                entity.Property(
                        x => x.Currency)
                    .HasMaxLength(3);


                entity.Property(
                        x => x.Status)
                    .HasMaxLength(30);


                entity.Property(
                        x => x.ScreeningStatus)
                    .HasMaxLength(30);


                entity.Property(x => x.SenderCountry)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.ReceiverCountry)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SenderAgent)
                    .HasMaxLength(100)
                    .IsRequired();

                entity.Property(x => x.SenderDateOfBirth)
                    .HasColumnType("date");

                entity.Property(x => x.ReceiverDateOfBirth)
                    .HasColumnType("date");

                entity.Property(x => x.SenderAddress)
                    .HasMaxLength(300);

                entity.Property(x => x.ReceiverAddress)
                    .HasMaxLength(300);

                entity.Property(x => x.SenderIdentificationNumber)
                    .HasMaxLength(100);

                entity.Property(x => x.PurposeOfRemittance)
                    .HasMaxLength(200)
                    .IsRequired();

                //entity.Property(x => x.SenderReference)
                //    .HasMaxLength(100)
                //    .IsRequired();

                //entity.Property(x => x.ReceiverReference)
                //    .HasMaxLength(100)
                //    .IsRequired();

                ConfigureCommonFields(entity);

                // Properties that DO NOT exist in dbo.Transactions
                entity.Ignore(x => x.CreatedBy);
                entity.Ignore(x => x.DeleteBy);
                entity.Ignore(x => x.DeleteDate);
                entity.Ignore(x => x.IsActive);
                entity.Ignore(x => x.RowVersion);
                entity.Ignore(x => x.UpdatedBy);
                entity.Ignore(x => x.UpdatedDate);
                entity.Ignore(x => x.RowVersion);



                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // SCREENING MATCH
        // -----------------------------------------------------

        modelBuilder.Entity<ScreeningMatch>(
            entity =>
            {
                entity.ToTable(
                    "ScreeningMatches",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.SubjectName)
                    .HasMaxLength(200);


                entity.Property(
                        x => x.MatchedName)
                    .HasMaxLength(200);


                entity.Property(
                        x => x.MatchScore)
                    .HasPrecision(5, 2);


                entity.Property(
                        x => x.MatchStatus)
                    .HasMaxLength(30);


                entity.Property(
                        x => x.SourceName)
                    .HasMaxLength(150);


                entity.Property(
                        x => x.ListVersion)
                    .HasMaxLength(50);


                entity.Property(
                        x => x.ComparedFields)
                    .HasMaxLength(500);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // RISK ASSESSMENT
        // -----------------------------------------------------

        modelBuilder.Entity<RiskAssessment>(
            entity =>
            {
                entity.ToTable(
                    "RiskAssessments",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.HasIndex(
                        x => x.TransactionId)
                    .IsUnique();


                entity.Property(
                        x => x.RiskLevel)
                    .HasMaxLength(20);


                entity.Property(
                        x => x.ModelVersion)
                    .HasMaxLength(50);


                entity.Property(
                        x => x.Factors)
                    .HasMaxLength(2000);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // AML DECISION
        // -----------------------------------------------------

        modelBuilder.Entity<AmlDecision>(
            entity =>
            {
                entity.ToTable(
                    "AmlDecisions",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.HasIndex(
                        x => x.TransactionId)
                    .IsUnique();


                entity.Property(
                        x => x.CorrelationId)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Decision)
                    .HasMaxLength(20);


                entity.Property(
                        x => x.Reasons)
                    .HasMaxLength(2000);


                entity.Property(
                        x => x.RuleVersions)
                    .HasMaxLength(1000);


                entity.Property(
                        x => x.ModelVersion)
                    .HasMaxLength(50);


                entity.Property(
                        x => x.ListVersions)
                    .HasMaxLength(500);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // COMPLIANCE ALERT
        // -----------------------------------------------------

        modelBuilder.Entity<ComplianceAlert>(
            entity =>
            {
                entity.ToTable(
                    "ComplianceAlerts",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.AlertReference
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_ComplianceAlerts_Partner_Reference")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                entity.Property(
                        x => x.AlertReference)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Severity)
                    .HasMaxLength(20);


                entity.Property(
                        x => x.Reason)
                    .HasMaxLength(2000);


                entity.Property(
                        x => x.Status)
                    .HasMaxLength(30);


                entity.Property(
                        x => x.Resolution)
                    .HasMaxLength(2000);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // COMPLIANCE CASE
        // -----------------------------------------------------

        modelBuilder.Entity<ComplianceCase>(
            entity =>
            {
                entity.ToTable(
                    "ComplianceCases",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.CaseReference
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_ComplianceCases_Partner_Reference")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                entity.Property(
                        x => x.CaseReference)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Status)
                    .HasMaxLength(30);


                entity.Property(
                        x => x.Disposition)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Notes)
                    .HasMaxLength(4000);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });
    }


    // =========================================================
    // RISK SCORING
    // =========================================================

    private void ConfigureRiskScoring(
        ModelBuilder modelBuilder)
    {
        // -----------------------------------------------------
        // RISK FACTOR
        // -----------------------------------------------------

        modelBuilder.Entity<RiskFactor>(
            entity =>
            {
                entity.ToTable(
                    "RiskFactors",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.FactorCode
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_RiskFactors_Partner_FactorCode")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                entity.Property(
                        x => x.FactorCode)
                    .HasMaxLength(50)
                    .IsRequired();


                entity.Property(
                        x => x.FactorName)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.ScoreCategory)
                    .HasMaxLength(20)
                    .IsRequired();


                entity.Property(
                        x => x.ValueType)
                    .HasMaxLength(20)
                    .IsRequired();


                entity.Property(
                        x => x.WeightPercent)
                    .HasPrecision(5, 2);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // RISK FACTOR RULE
        // -----------------------------------------------------

        modelBuilder.Entity<RiskFactorRule>(
            entity =>
            {
                entity.ToTable(
                    "RiskFactorRules",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.ValueCode)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.ValueName)
                    .HasMaxLength(200);


                entity.Property(
                        x => x.MinimumValue)
                    .HasPrecision(18, 2);


                entity.Property(
                        x => x.MaximumValue)
                    .HasPrecision(18, 2);


                entity.Property(
                        x => x.ApprovalStatus)
                    .HasMaxLength(30)
                    .IsRequired();


                entity.Property(
                        x => x.ApprovedBy)
                    .HasMaxLength(100);


                entity.HasOne<RiskFactor>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.RiskFactorId)
                    .OnDelete(
                        DeleteBehavior.Restrict);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.RiskFactorId,
                            x.RuleVersion
                        })

                    .HasDatabaseName(
                        "IX_RiskFactorRules_Partner_Factor_Version");


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // RISK BAND
        // -----------------------------------------------------

        modelBuilder.Entity<RiskBand>(
            entity =>
            {
                entity.ToTable(
                    "RiskBands",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.RiskLevel)
                    .HasMaxLength(20)
                    .IsRequired();


                entity.Property(
                        x => x.Decision)
                    .HasMaxLength(20)
                    .IsRequired();


                entity.Property(
                        x => x.ApprovalStatus)
                    .HasMaxLength(30)
                    .IsRequired();


                entity.Property(
                        x => x.ApprovedBy)
                    .HasMaxLength(100);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.BandVersion,
                            x.RiskLevel
                        })

                    .HasDatabaseName(
                        "IX_RiskBands_Partner_Version_Level");


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // RISK MODEL
        // -----------------------------------------------------

        modelBuilder.Entity<RiskModel>(
            entity =>
            {
                entity.ToTable(
                    "RiskModels",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.ModelCode)
                    .HasMaxLength(50)
                    .IsRequired();


                entity.Property(
                        x => x.CustomerWeightPercent)
                    .HasPrecision(5, 2);


                entity.Property(
                        x => x.TransactionWeightPercent)
                    .HasPrecision(5, 2);


                entity.Property(
                        x => x.ScreeningWeightPercent)
                    .HasPrecision(5, 2);


                entity.Property(
                        x => x.ApprovalStatus)
                    .HasMaxLength(30)
                    .IsRequired();


                entity.Property(
                        x => x.ApprovedBy)
                    .HasMaxLength(100);


                entity.HasIndex(
                        x => new
                        {
                            x.PartnerId,
                            x.ModelCode,
                            x.ModelVersion
                        })

                    .IsUnique()

                    .HasDatabaseName(
                        "UX_RiskModels_Partner_Code_Version")

                    .HasFilter(
                        "[DeleteFg] = 'N'");


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });


        // -----------------------------------------------------
        // RISK ASSESSMENT FACTOR
        // -----------------------------------------------------

        modelBuilder.Entity<RiskAssessmentFactor>(
            entity =>
            {
                entity.ToTable(
                    "RiskAssessmentFactors",
                    "dbo");


                entity.HasKey(
                    x => x.Id);


                entity.Property(
                        x => x.FactorCode)
                    .HasMaxLength(50)
                    .IsRequired();


                entity.Property(
                        x => x.InputValue)
                    .HasMaxLength(500)
                    .IsRequired();


                entity.Property(
                        x => x.WeightPercent)
                    .HasPrecision(5, 2);


                entity.Property(
                        x => x.WeightedScore)
                    .HasPrecision(8, 2);


                entity.Property(
                        x => x.Explanation)
                    .HasMaxLength(1000)
                    .IsRequired();


                entity.HasOne<RiskAssessment>()
                    .WithMany()
                    .HasForeignKey(
                        x => x.RiskAssessmentId)
                    .OnDelete(
                        DeleteBehavior.Restrict);


                ConfigureCommonFields(
                    entity);


                entity.HasQueryFilter(
                    "SoftDeleteFilter",
                    x =>
                        x.DeleteFg == "N");


                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });
    }


    // =========================================================
    // AUDIT LOG
    // =========================================================

    private void ConfigureAuditLog(
        ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AuditLog>(
            entity =>
            {
                entity.ToTable(
                    "AuditLogs",
                    "dbo");


                entity.HasKey(
                    x => x.AuditLogId);


                entity.Property(
                        x => x.Username)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.Action)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.EntityType)
                    .HasMaxLength(100)
                    .IsRequired();


                entity.Property(
                        x => x.EntityId)
                    .HasMaxLength(100);


                entity.Property(
                        x => x.Details)
                    .HasMaxLength(2000);


                /*
                 * AuditLog must now have PartnerId.
                 *
                 * Do NOT keep ClientId.
                 */

                entity.HasQueryFilter(
                    "PartnerFilter",
                    x =>
                        CurrentPartnerId > 0

                        &&

                        x.PartnerId ==
                            CurrentPartnerId);
            });
    }


    // =========================================================
    // BASE ENTITY CONFIGURATION
    // =========================================================

    private static void ConfigureCommonFields<TEntity>(
        EntityTypeBuilder<TEntity> entity)

        where TEntity : BaseEntity
    {
        entity.Property(
                x => x.DeleteFg)
            .HasMaxLength(1)
            .IsFixedLength()
            .HasDefaultValue("N");


        entity.Property(
                x => x.CreatedBy)
            .HasMaxLength(100);


        entity.Property(
                x => x.UpdatedBy)
            .HasMaxLength(100);


        entity.Property(
                x => x.DeleteBy)
            .HasMaxLength(100);


        entity.Property(
                x => x.RowVersion)
            .IsRowVersion();
    }
}