-- Local development only (run with --seed). Same product ids and prices as the Order and Inventory samples.
INSERT INTO [Tags] ([Id], [Name], [Description]) VALUES
    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa', N'cable', N'Cables'),
    ('bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb', N'switch', N'Switches');

INSERT INTO [Products] ([Id], [FriendlyUrl], [Name], [ShortDescription], [ProductImage], [Description], [ProductSize],
                        [Price], [PriceDiscounted], [PricePartner], [Published], [PublishedBy], [PublishedOn], [CreatedBy], [CreatedOn]) VALUES
    ('11111111-1111-1111-1111-111111111111', N'sample-cable-10m', N'Sample cable 10m', N'Copper cable, 10 m', N'https://placehold.co/600x400',
     N'**Copper** cable, 2.5 mm²', N'Medium', 30.00, 25.00, 20.00, 1, N'seed', SYSDATETIMEOFFSET(), N'seed', SYSDATETIMEOFFSET()),
    ('22222222-2222-2222-2222-222222222222', N'sample-switch', N'Sample switch', N'Wall switch', N'https://placehold.co/600x400',
     NULL, N'Small', 12.50, NULL, NULL, 1, N'seed', SYSDATETIMEOFFSET(), N'seed', SYSDATETIMEOFFSET());

INSERT INTO [ProductTags] ([ProductId], [TagId]) VALUES
    ('11111111-1111-1111-1111-111111111111', 'aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaaa'),
    ('22222222-2222-2222-2222-222222222222', 'bbbbbbbb-bbbb-bbbb-bbbb-bbbbbbbbbbbb');
