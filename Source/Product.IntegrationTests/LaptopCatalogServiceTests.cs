using Microsoft.EntityFrameworkCore;

using Product.Api.Domain;
using Product.Api.Features.Catalog;

using Shouldly;

namespace Product.IntegrationTests;

// Runs against the seeded laptops: 124 Apple models 1989-2026 (Seed/0003_AppleLaptops.sql), 73 Dell models 2005-2026
// (Seed/0004_LaptopPhotosAndDell.sql), 32 Lenovo models 2022-2026 (Seed/0006_LenovoLaptops.sql), 38 HP models 2022-2026
// (Seed/0007_HpLaptops.sql), 32 Asus models 2022-2025 (Seed/0008_AsusLaptops.sql), 26 Acer models 2022-2025
// (Seed/0009_AcerLaptops.sql), 27 MSI models 2022-2026 (Seed/0010_MsiLaptops.sql), 24 Samsung models 2022-2026
// (Seed/0011_SamsungLaptops.sql), 13 Microsoft Surface models 2022-2026 (Seed/0012_MicrosoftLaptops.sql) and 15 Razer
// Blades 2022-2026 (Seed/0013_RazerLaptops.sql) and 15 Gigabyte models 2022-2025 (Seed/0014_GigabyteLaptops.sql).
[TestClass]
public sealed class LaptopCatalogServiceTests
{
    private const int SeededLaptops = 419;

    private static Task<LaptopPage> SearchAsync(LaptopQuery query)
    {
        var sut = new LaptopCatalogService(Database.NewDb());

        return sut.SearchAsync(query, CancellationToken.None);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldListEverySeededLaptop_AndLeaveOutProductsWithoutSpecs()
    {
        // Arrange
        var query = new LaptopQuery(PageSize: LaptopCatalogService.MaxPageSize);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(SeededLaptops);
        page.Items.Count.ShouldBe(LaptopCatalogService.MaxPageSize);
        page.Items.ShouldNotContain(i => i.FriendlyUrl == "sample-cable-10m");
        page.Items[0].Year.ShouldBe(2026);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCombineJoinsRangesAndDates()
    {
        // Arrange: Apple-silicon MacBook Airs since 2020 at most 1.3 kg, lightest first.
        var query = new LaptopQuery(Lines: [ProductLine.MacBookAir], ChipMakers: ["Apple"], YearFrom: 2020, WeightMax: 1.3m, Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Items.Select(i => i.Name).ShouldBe([
                "MacBook Air (M1, 2020)",
                "MacBook Air (M2, 2022)",
                "MacBook Air (13-inch, M3, 2024)",
                "MacBook Air (13-inch, M4, 2025)",
                "MacBook Air (13-inch, M5, 2026)"
            ]
        );
        page.Items.ShouldAllBe(i => i.ProcessorMaker == "Apple");
    }

    [TestMethod]
    [DataRow(CpuArchitecture.PowerPC, 24)]
    [DataRow(CpuArchitecture.M68k, 14)]
    [DataRow(CpuArchitecture.Arm64, 46)]
    public async Task SearchAsync_ShouldFilterByProcessorArchitecture(CpuArchitecture architecture, int expected)
    {
        // Arrange
        var query = new LaptopQuery(Architectures: [architecture]);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(expected);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldRequireEveryFeature_AndMatchArrayColours()
    {
        // Arrange
        var touchBar = new LaptopQuery(Features: [LaptopFeatures.TouchBar, LaptopFeatures.TouchId]);
        var skyBlue = new LaptopQuery(Color: "Sky Blue");

        // Act
        var touchBarPage = await SearchAsync(touchBar);
        var skyBluePage = await SearchAsync(skyBlue);

        // Assert
        touchBarPage.Total.ShouldBe(13);
        skyBluePage.Total.ShouldBe(4);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldFilterByMemoryAndStorage()
    {
        // Arrange
        var query = new LaptopQuery(RamMinGb: 24, StorageMinGb: 512, StorageType: StorageType.Ssd);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(51);
        page.Items.ShouldAllBe(i => i.RamMb >= 24 * 1024);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldFilterAndSortOnTheDiscountedPrice()
    {
        // Arrange: the 13-inch M3 Air is 1,099 less 10% (989), just under the 31 laptops at 999.
        var query = new LaptopQuery(PriceMin: 900, PriceMax: 990, Sort: LaptopSort.PriceDesc);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Items[0].Name.ShouldBe("MacBook Air (13-inch, M3, 2024)");
        page.Items[0].PriceDiscounted.ShouldBe(989);
        page.Items.Select(i => i.PriceDiscounted ?? i.Price).ShouldBeInOrder(SortDirection.Descending);
        page.Items.ShouldAllBe(i => (i.PriceDiscounted ?? i.Price) >= 900 && (i.PriceDiscounted ?? i.Price) <= 990);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldMatchEveryWord_InNameOrProcessor()
    {
        // Arrange
        var query = new LaptopQuery(Search: "TITANIUM g4");

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Items.Select(i => i.Name).ShouldBe(["PowerBook G4 (Titanium DVI)", "PowerBook G4 (Titanium)"]);
    }

    [TestMethod]
    [DataRow(LaptopSort.Oldest, "Macintosh Portable")]
    [DataRow(LaptopSort.PriceAsc, "Acer Aspire Go 15 (AG15-31P, 2023)")]
    [DataRow(LaptopSort.LargestScreen, "Razer Blade 18 (2025)")]
    public async Task SearchAsync_ShouldSort(LaptopSort sort, string first)
    {
        // Arrange: the Aspire Go 15 sells at 20% off (239), below the 319 Aspire 3 and the 359 IdeaPad Slim 3i.
        var query = new LaptopQuery(Sort: sort, PageSize: 1);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Items.Single().Name.ShouldBe(first);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldPageWithoutOverlap_WhenTheSortKeyTies()
    {
        // Arrange: three 12-inch MacBooks weigh 0.92 kg, the lightest Apple laptops.
        var first = new LaptopQuery(Makers: ["Apple"], Sort: LaptopSort.Lightest, PageSize: 2);
        var second = first with { Page = 2 };

        // Act
        var page1 = await SearchAsync(first);
        var page2 = await SearchAsync(second);

        // Assert
        page1.Items.Concat(page2.Items).Select(i => i.Id).Distinct().Count().ShouldBe(4);
        page1.Items.ShouldAllBe(i => i.WeightKg == 0.92m);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEachFacet_WithoutItsOwnFilter()
    {
        // Arrange
        var query = new LaptopQuery(Lines: [ProductLine.MacBookAir], ChipMakers: ["Apple"]);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(9);
        // Lines ignore the line filter: every line with an Apple chip.
        page.Facets.Lines.ShouldBe([new FacetCount("MacBookAir", 9), new FacetCount("MacBookNeo", 1), new FacetCount("MacBookPro", 15)]);
        // Chip makers ignore the chip-maker filter: every MacBook Air's chip maker.
        page.Facets.ChipMakers.ShouldBe([new FacetCount("Apple", 9), new FacetCount("Intel", 17)]);
        page.Facets.Architectures.ShouldBe([new FacetCount("Arm64", 9)]);
        page.Facets.Years.Sum(y => y.Count).ShouldBe(9);
        page.Facets.Colors.ShouldContain(new FacetCount("Sky Blue", 4));
        page.Facets.WeightKg.ShouldBe(new ValueRange(1.24m, 1.51m));
    }

    [TestMethod]
    public async Task SearchAsync_ShouldTellTheLaptopMakerFromTheChipMaker()
    {
        // Arrange: Dell laptops with AMD chips; Apple never used AMD.
        var query = new LaptopQuery(Makers: ["Dell"], ChipMakers: ["AMD"], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Items.Select(i => i.Name).ShouldBe(["Alienware m16 R1 AMD", "Dell Inspiron 16 (5635)"]);
        page.Items.ShouldAllBe(i => i.Maker == "Dell" && i.ProcessorMaker == "AMD");
        // The brand facet ignores the brand filter: Apple has no AMD laptops at all, so it isn't listed.
        page.Facets.Makers.ShouldBe([
                new FacetCount("Acer", 4),
                new FacetCount("Asus", 10),
                new FacetCount("Dell", 2),
                new FacetCount("Gigabyte", 1),
                new FacetCount("HP", 8),
                new FacetCount("Lenovo", 5),
                new FacetCount("MSI", 1),
                new FacetCount("Razer", 5)
            ]
        );
        page.Facets.ChipMakers.ShouldBe([new FacetCount("AMD", 2), new FacetCount("Intel", 69), new FacetCount("Qualcomm", 2)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountBrands_AndFindArmWindowsLaptops()
    {
        // Arrange
        var all = new LaptopQuery(Makers: ["Dell"]);
        var arm = new LaptopQuery(Makers: ["Dell"], Architectures: [CpuArchitecture.Arm64]);

        // Act
        var allPage = await SearchAsync(all);
        var armPage = await SearchAsync(arm);

        // Assert
        allPage.Total.ShouldBe(73);
        allPage.Facets.Makers.ShouldBe([
                new FacetCount("Acer", 26),
                new FacetCount("Apple", 124),
                new FacetCount("Asus", 32),
                new FacetCount("Dell", 73),
                new FacetCount("Gigabyte", 15),
                new FacetCount("HP", 38),
                new FacetCount("Lenovo", 32),
                new FacetCount("Microsoft", 13),
                new FacetCount("MSI", 27),
                new FacetCount("Razer", 15),
                new FacetCount("Samsung", 24)
            ]
        );
        armPage.Items.ShouldAllBe(i => i.ProcessorMaker == "Qualcomm");
        armPage.Total.ShouldBe(2);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldMatchTheNewFeatureFlags()
    {
        // Arrange
        var query = new LaptopQuery(Features: [LaptopFeatures.Touchscreen, LaptopFeatures.Fingerprint]);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(36);
        page.Facets.Makers.ShouldBe([
                new FacetCount("Acer", 2),
                new FacetCount("Asus", 1),
                new FacetCount("Dell", 5),
                new FacetCount("HP", 6),
                new FacetCount("Lenovo", 4),
                new FacetCount("Microsoft", 1),
                new FacetCount("MSI", 1),
                new FacetCount("Samsung", 16)
            ]
        );
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEveryLenovoLine_WhileOneIsChosen()
    {
        // Arrange
        var query = new LaptopQuery(Makers: ["Lenovo"], Lines: [ProductLine.Legion], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(5);
        page.Items[0].Name.ShouldBe("Lenovo Legion 5 Pro Gen 7");
        page.Facets.Lines.ShouldBe([
                new FacetCount("IdeaPad", 5),
                new FacetCount("Legion", 5),
                new FacetCount("ThinkBook", 5),
                new FacetCount("ThinkPad", 12),
                new FacetCount("Yoga", 5)
            ]
        );
        page.Facets.ChipMakers.ShouldBe([new FacetCount("AMD", 2), new FacetCount("Intel", 3)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEveryHpLine_WhileOneIsChosen()
    {
        // Arrange: HP moved its consumer laptops to the OmniBook name in 2025.
        var query = new LaptopQuery(Makers: ["HP"], Lines: [ProductLine.OmniBook], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(7);
        page.Items[0].Name.ShouldBe("HP OmniBook X 14 (2024)");
        page.Facets.Lines.ShouldBe([
                new FacetCount("EliteBook", 6),
                new FacetCount("Envy", 5),
                new FacetCount("Omen", 5),
                new FacetCount("OmniBook", 7),
                new FacetCount("Pavilion", 5),
                new FacetCount("Spectre", 5),
                new FacetCount("ZBook", 5)
            ]
        );
        page.Facets.ChipMakers.ShouldBe([new FacetCount("AMD", 2), new FacetCount("Intel", 2), new FacetCount("Qualcomm", 3)]);
        page.Facets.Architectures.ShouldBe([new FacetCount("Arm64", 3), new FacetCount("X86_64", 4)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEveryAsusLine_WhileRogIsChosen()
    {
        // Arrange
        var query = new LaptopQuery(Makers: ["Asus"], Lines: [ProductLine.Rog], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(7);
        page.Items[0].Name.ShouldBe("Asus ROG Flow Z13 (GZ301, 2022)");
        page.Facets.Lines.ShouldBe([
                new FacetCount("ExpertBook", 4),
                new FacetCount("ProArt", 4),
                new FacetCount("Rog", 7),
                new FacetCount("Tuf", 5),
                new FacetCount("Vivobook", 5),
                new FacetCount("Zenbook", 7)
            ]
        );
        page.Facets.ChipMakers.ShouldBe([new FacetCount("AMD", 3), new FacetCount("Intel", 4)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEveryAcerLine_WhilePredatorIsChosen()
    {
        // Arrange
        var query = new LaptopQuery(Makers: ["Acer"], Lines: [ProductLine.Predator], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(5);
        page.Items[0].Name.ShouldBe("Acer Predator Helios 16 (PH16-71, 2023)");
        page.Facets.Lines.ShouldBe([
                new FacetCount("Aspire", 5),
                new FacetCount("Nitro", 5),
                new FacetCount("Predator", 5),
                new FacetCount("Swift", 7),
                new FacetCount("TravelMate", 4)
            ]
        );
        page.Facets.ChipMakers.ShouldBe([new FacetCount("Intel", 5)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEveryMsiLine_WhileRaiderIsChosen()
    {
        // Arrange
        var query = new LaptopQuery(Makers: ["MSI"], Lines: [ProductLine.Raider], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(4);
        page.Items[0].Name.ShouldBe("MSI Raider GE76 (12UH, 2022)");
        page.Facets.Lines.ShouldBe([
                new FacetCount("Katana", 6),
                new FacetCount("Modern", 4),
                new FacetCount("Prestige", 5),
                new FacetCount("Raider", 4),
                new FacetCount("Stealth", 5),
                new FacetCount("Titan", 3)
            ]
        );
        page.Facets.ChipMakers.ShouldBe([new FacetCount("Intel", 4)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEverySamsungLine_WhileGalaxyBookProIsChosen()
    {
        // Arrange: the Pro line includes the Pro 360 convertibles.
        var query = new LaptopQuery(Makers: ["Samsung"], Lines: [ProductLine.GalaxyBookPro], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(9);
        page.Items[0].Name.ShouldBe("Samsung Galaxy Book2 Pro (2022)");
        page.Facets.Lines.ShouldBe([
                new FacetCount("GalaxyBook", 8),
                new FacetCount("GalaxyBookEdge", 4),
                new FacetCount("GalaxyBookPro", 9),
                new FacetCount("GalaxyBookUltra", 3)
            ]
        );
        page.Facets.Architectures.ShouldBe([new FacetCount("X86_64", 9)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEverySurfaceLine_WhileSurfaceLaptopIsChosen()
    {
        // Arrange: the Surface Laptop moved to Snapdragon in 2024 but kept Intel models.
        var query = new LaptopQuery(Makers: ["Microsoft"], Lines: [ProductLine.SurfaceLaptop], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(10);
        page.Items[0].Year.ShouldBe(2022);
        page.Facets.Lines.ShouldBe([
                new FacetCount("SurfaceLaptop", 10),
                new FacetCount("SurfaceLaptopGo", 2),
                new FacetCount("SurfaceLaptopStudio", 1)
            ]
        );
        page.Facets.Architectures.ShouldBe([new FacetCount("Arm64", 5), new FacetCount("X86_64", 5)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldListRazerBlades_BiggestScreenFirst()
    {
        // Arrange: Razer makes one line, the Blade, in five sizes, with AMD chips in the smaller ones.
        var query = new LaptopQuery(Makers: ["Razer"], Sort: LaptopSort.LargestScreen);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(15);
        page.Items[0].Name.ShouldBe("Razer Blade 18 (2025)");
        page.Items.Select(i => i.ScreenInches).ShouldBeInOrder(SortDirection.Descending);
        page.Facets.Lines.ShouldBe([new FacetCount("Blade", 15)]);
        page.Facets.ChipMakers.ShouldBe([new FacetCount("AMD", 5), new FacetCount("Intel", 10)]);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldCountEveryGigabyteLine_WhileAorusIsChosen()
    {
        // Arrange
        var query = new LaptopQuery(Makers: ["Gigabyte"], Lines: [ProductLine.Aorus], Sort: LaptopSort.Oldest);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(7);
        page.Items[0].Name.ShouldBe("Gigabyte Aorus 15 (XE5, 2022)");
        page.Facets.Lines.ShouldBe([new FacetCount("Aero", 4), new FacetCount("Aorus", 7), new FacetCount("GigabyteGaming", 4)]);
        page.Facets.ChipMakers.ShouldBe([new FacetCount("Intel", 7)]);
    }

    [TestMethod]
    public async Task Seed_ShouldGiveEveryLaptopACreditedPhoto()
    {
        // Arrange
        await using var db = Database.NewDb();

        // Act
        var laptops = await db.Products.AsNoTracking()
            .Where(p => p.Spec != null)
            .Select(p => new { p.Name, p.ProductImage, p.ImageCredit })
            .ToListAsync();

        // Assert
        laptops.Count.ShouldBe(SeededLaptops);
        laptops.ShouldAllBe(p => p.ProductImage.StartsWith("https://") && !p.ProductImage.Contains("placehold") && p.ImageCredit != null);
        // A stand-in photo of an earlier model says so (Seed/0005_DellPhotos.sql).
        laptops.Single(p => p.Name == "Dell Precision 5690").ImageCredit.ShouldStartWith("Pictured: Dell Precision 7510, not this exact model. Photo:");
        laptops.Single(p => p.Name == "HP OmniBook X 14 (2024)").ImageCredit.ShouldStartWith("Photo:");
        laptops.Single(p => p.Name == "Acer Aspire Vero 14 (AV14-51, 2022)").ImageCredit.ShouldStartWith("Photo:");
        laptops.Single(p => p.Name == "MSI Thin GF63 (12UC, 2022)").ImageCredit.ShouldStartWith("Photo:");
        laptops.Single(p => p.Name == "Samsung Galaxy Book3 Pro 360 (2023)").ImageCredit.ShouldStartWith("Photo:");
        laptops.Single(p => p.Name == "Microsoft Surface Laptop 7th Edition (13.8-inch, 2024)").ImageCredit.ShouldStartWith("Photo:");
        // No free photo of a Gigabyte laptop exists, so its stand-in says it is another brand.
        laptops.Single(p => p.Name == "Gigabyte Aero X16 (2025)").ImageCredit.ShouldStartWith("Pictured: an exone go gaming laptop, not a Gigabyte laptop.");
    }

    [TestMethod]
    public async Task SearchAsync_ShouldReturnEmptyPage_WhenNothingMatches()
    {
        // Arrange
        var query = new LaptopQuery(WeightMax: 0.5m);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(0);
        page.Items.ShouldBeEmpty();
        page.Facets.Lines.ShouldBeEmpty();
        page.Facets.Price.ShouldBeNull();
    }

    [TestMethod]
    public async Task SearchAsync_ShouldReturnNoItems_ButTheTotal_PastTheLastPage()
    {
        // Arrange
        var query = new LaptopQuery(Page: 100);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Items.ShouldBeEmpty();
        page.Total.ShouldBe(SeededLaptops);
    }

    [TestMethod]
    public async Task SearchAsync_ShouldFindNothing_InStock_WhenNoStockWasSeeded()
    {
        // Arrange
        var query = new LaptopQuery(InStock: true);

        // Act
        var page = await SearchAsync(query);

        // Assert
        page.Total.ShouldBe(0);
    }

    [TestMethod]
    public async Task GetAsync_ShouldIncludeSpec_WithBothManufacturers()
    {
        // Arrange
        var sut = new CatalogService(Database.NewDb());

        // Act
        var product = await sut.GetAsync("powerbook-g4-titanium", false, CancellationToken.None);

        // Assert
        product.ShouldNotBeNull();
        product.Spec.ShouldNotBeNull();
        product.Spec.Manufacturer.ShouldBe("Apple");
        product.Spec.ProcessorMaker.ShouldBe("Motorola");
        product.Spec.Architecture.ShouldBe(CpuArchitecture.PowerPC);
        product.Spec.ReleaseDate.ShouldBe(new DateOnly(2001, 1, 9));
        product.Spec.DiscontinuedDate.ShouldBe(new DateOnly(2002, 11, 6));
        product.Spec.Colors.ShouldBe(["Titanium"]);
        product.ImageCreditHtml.ShouldNotBeNull();
        product.ImageCreditHtml.ShouldContain("<a href=\"https://commons.wikimedia.org/wiki/File:PowerBook_G4_Titanium.JPG\">");
        product.ImageCreditHtml.ShouldContain("CC0");
    }
}
