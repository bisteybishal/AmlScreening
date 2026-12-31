using AmlScreening.Domain.Entities;
using System.ComponentModel.DataAnnotations;

namespace AmlScreening.Portal.ViewModels;

public sealed class AmlRecordsPageViewModel
{
    public AmlRecordInputModel Input { get; set; }
        = new();

    public IReadOnlyList<AmlRecord> Records { get; set; }
        = Array.Empty<AmlRecord>();

    public string Search { get; set; }
        = string.Empty;

    public string RecordType { get; set; }
        = string.Empty;

    public string Status { get; set; }
        = string.Empty;

    public string? ErrorMessage { get; set; }

    public int TotalRecords { get; set; }

    public int ActiveRecords { get; set; }

    public int IndividualRecords { get; set; }

    public int EntityRecords { get; set; }

    public int CountriesCovered { get; set; }

    public int Page { get; set; } = 1;

    public int PageSize { get; set; } = 5;

    public int FilteredRecords { get; set; }

    public int TotalPages { get; set; } = 1;


    public int FirstRecordNumber =>
        FilteredRecords == 0
            ? 0
            : ((Page - 1)
               * PageSize) + 1;


    public int LastRecordNumber =>
        Math.Min(
            Page * PageSize,
            FilteredRecords);


    public bool HasPreviousPage =>
        Page > 1;


    public bool HasNextPage =>
        Page < TotalPages;


    public IReadOnlyList<string> RecordTypes
    {
        get;
        set;
    } = AmlRecordOptions.RecordTypes;
}


public sealed class AmlRecordInputModel
{
    public int Id { get; set; }


    /*
     * Used for concurrency check
     * during Edit.
     */
    public byte[] RowVersion { get; set; }
        = Array.Empty<byte>();


    [Required]
    [StringLength(50)]
    [Display(Name = "Record type")]
    public string RecordType { get; set; } = "Individual";


    [Required]
    [StringLength(200)]
    [Display(Name = "Full name / Entity name")]
    public string FullName { get; set; }
        = string.Empty;


    [DataType(DataType.Date)]
    [Display(Name ="Date of birth / Incorporation")]
    public DateTime? DateOfBirth { get; set; }

    [StringLength(20)]
    public string? Gender { get; set; }
    [Required]
    [StringLength(300)]
    public string Country { get; set; } = string.Empty;


    [StringLength(100)]
    public string Nationality { get; set; } = string.Empty;


    
    [StringLength(150)]
    [Display( Name ="Reference number")]
    public string? ReferenceNo { get; set; }= string.Empty;


    [Required]
    [StringLength(150)]
    [Display(
        Name =
            "Watchlist  Source")]
    public string SourceName { get; set; }
        = string.Empty;


    [StringLength(1000)]
    public string Remarks { get; set; }
        = string.Empty;


    [Display(
        Name =
            "Active record")]
    public bool IsActive { get; set; }
        = true;

    [StringLength(1000)]
    public string? Aliases { get; set; }


    [StringLength(200)]
    public string? Occupation { get; set; }


    [StringLength(300)]
    public string? Position { get; set; }


    [StringLength(500)]
    [Display(Name = "Political parties")]
    public string? PoliticalParties { get; set; }


    [Display(Name = "Social media links")]
    public string? SocialMediaLinks { get; set; }
    public string? Description { get; set; }
    public IReadOnlyList<string> RecordTypes{get; set;} = AmlRecordOptions.RecordTypes;
    public IReadOnlyList<string> Countries{get;set;} = AmlRecordOptions.Countries;


    public IReadOnlyList<string> Nationalities { get; set;} = AmlRecordOptions.Nationalities;
    public IReadOnlyList<string> Sources{ get; set; } = Array.Empty<string>();
}


public static class AmlRecordOptions
{
    public static readonly
        IReadOnlyList<string>
        RecordTypes =
    [
        "Individual",
        "Entity",
        "Vessel"
    ];


    /*
     * Keep this temporarily.
     *
     * Later we will load Country and
     * Nationality from your Dropdown table.
     */

    public static readonly
        IReadOnlyList<string>
        Countries =
    [
        "Nepal",
        "India",
        "China",
        "United States",
        "United Kingdom",
        "United Arab Emirates",
        "Jordan",
        "Panama"
    ];


    public static readonly
        IReadOnlyList<string>
        Nationalities =
    [
        "Nepali",
        "Indian",
        "Chinese",
        "American",
        "British",
        "Jordanian",
        "Panamanian"
    ];


    public static readonly
        IReadOnlyList<string>
        Sources =
    [
        "PEP Local",
        "PEP International",
        "EU Sanctions",
        "UN Sanctions",
        "OFAC",
        "CIB",
        "Other List"
    ];
}
