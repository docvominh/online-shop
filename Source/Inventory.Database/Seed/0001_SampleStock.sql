-- Local development only (run with --seed). Same product ids as Order.Database's sample products.
INSERT INTO [StockItems] ([ProductId], [OnHand], [Reserved]) VALUES
    ('11111111-1111-1111-1111-111111111111', 5, 0),
    ('22222222-2222-2222-2222-222222222222', 0, 0);
