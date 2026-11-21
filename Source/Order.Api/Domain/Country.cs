using System.Text.RegularExpressions;

namespace Order.Api.Domain;

// Countries the shop ships to, with their states and postcode formats. Codes are what orders store.
public sealed record CountryInfo(string Name, string PhonePrefix, IReadOnlyDictionary<string, string> States, Regex PostCode);

public static partial class Country
{
    public static readonly IReadOnlyDictionary<string, CountryInfo> All = new Dictionary<string, CountryInfo>
    {
        ["AU"] = new ("Australia", "+61", Australia, FourDigits()),
        ["NZ"] = new ("New Zealand", "+64", NewZealand, FourDigits()),
        ["US"] = new ("United States", "+1", UnitedStates, ZipCode())
    };

    private static IReadOnlyDictionary<string, string> Australia => new Dictionary<string, string>
    {
        ["ACT"] = "Australian Capital Territory",
        ["NSW"] = "New South Wales",
        ["NT"] = "Northern Territory",
        ["QLD"] = "Queensland",
        ["SA"] = "South Australia",
        ["TAS"] = "Tasmania",
        ["VIC"] = "Victoria",
        ["WA"] = "Western Australia"
    };

    private static IReadOnlyDictionary<string, string> NewZealand => new Dictionary<string, string>
    {
        ["AUK"] = "Auckland",
        ["BOP"] = "Bay of Plenty",
        ["CAN"] = "Canterbury",
        ["GIS"] = "Gisborne",
        ["HKB"] = "Hawke's Bay",
        ["MWT"] = "Manawatu-Whanganui",
        ["MBH"] = "Marlborough",
        ["NSN"] = "Nelson",
        ["NTL"] = "Northland",
        ["OTA"] = "Otago",
        ["STL"] = "Southland",
        ["TKI"] = "Taranaki",
        ["TAS"] = "Tasman",
        ["WKO"] = "Waikato",
        ["WGN"] = "Wellington",
        ["WTC"] = "West Coast"
    };

    private static IReadOnlyDictionary<string, string> UnitedStates => new Dictionary<string, string>
    {
        ["AL"] = "Alabama",
        ["AK"] = "Alaska",
        ["AZ"] = "Arizona",
        ["AR"] = "Arkansas",
        ["CA"] = "California",
        ["CO"] = "Colorado",
        ["CT"] = "Connecticut",
        ["DE"] = "Delaware",
        ["DC"] = "District of Columbia",
        ["FL"] = "Florida",
        ["GA"] = "Georgia",
        ["HI"] = "Hawaii",
        ["ID"] = "Idaho",
        ["IL"] = "Illinois",
        ["IN"] = "Indiana",
        ["IA"] = "Iowa",
        ["KS"] = "Kansas",
        ["KY"] = "Kentucky",
        ["LA"] = "Louisiana",
        ["ME"] = "Maine",
        ["MD"] = "Maryland",
        ["MA"] = "Massachusetts",
        ["MI"] = "Michigan",
        ["MN"] = "Minnesota",
        ["MS"] = "Mississippi",
        ["MO"] = "Missouri",
        ["MT"] = "Montana",
        ["NE"] = "Nebraska",
        ["NV"] = "Nevada",
        ["NH"] = "New Hampshire",
        ["NJ"] = "New Jersey",
        ["NM"] = "New Mexico",
        ["NY"] = "New York",
        ["NC"] = "North Carolina",
        ["ND"] = "North Dakota",
        ["OH"] = "Ohio",
        ["OK"] = "Oklahoma",
        ["OR"] = "Oregon",
        ["PA"] = "Pennsylvania",
        ["RI"] = "Rhode Island",
        ["SC"] = "South Carolina",
        ["SD"] = "South Dakota",
        ["TN"] = "Tennessee",
        ["TX"] = "Texas",
        ["UT"] = "Utah",
        ["VT"] = "Vermont",
        ["VA"] = "Virginia",
        ["WA"] = "Washington",
        ["WV"] = "West Virginia",
        ["WI"] = "Wisconsin",
        ["WY"] = "Wyoming"
    };

    // Text, not a number: many postcodes start with 0 (NT 08xx, Northland 0xxx, New England 0xxxx).
    [GeneratedRegex(@"^\d{4}$")]
    private static partial Regex FourDigits();

    // ZIP or ZIP+4.
    [GeneratedRegex(@"^\d{5}(-\d{4})?$")]
    private static partial Regex ZipCode();
}
