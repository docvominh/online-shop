-- Who took a product's photo and its licence (Markdown), shown under the photo; free licences such as CC BY-SA require
-- it. Matches ProductDbContext (EF Core GenerateCreateScript).

ALTER TABLE "Products" ADD "ImageCredit" character varying(500);
