-- Local development only (run with --seed). In production these rows come from Product.Api's ProductUpdated events.
INSERT INTO [Products] ([Id], [Name], [UnitPrice]) VALUES
    ('11111111-1111-1111-1111-111111111111', N'Sample cable 10m', 25.00),
    ('22222222-2222-2222-2222-222222222222', N'Sample switch', 12.50);
