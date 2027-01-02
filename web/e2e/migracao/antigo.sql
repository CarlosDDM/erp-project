-- Vendas gravadas antes das embalagens (esquema da migration AddCashOptions). Os Ids são fixos para a
-- comparação com o que a versão anterior respondia.
INSERT INTO "Companies" ("Id", "Name", "Type", "CreatedAt") OVERRIDING SYSTEM VALUE VALUES
  (1, 'Loja Antiga', 'Matriz', '2026-01-01T12:00:00Z');
INSERT INTO "Roles" ("Id", "Type") OVERRIDING SYSTEM VALUE VALUES (1, 'Caixa');
INSERT INTO "Users" ("Id", "Name", "Login", "HashedPassword", "CreatedAt") OVERRIDING SYSTEM VALUE VALUES
  (1, 'Operadora', 'operadora', 'x', '2026-01-01T12:00:00Z');
INSERT INTO "UserCompanies" ("UserId", "CompanyId", "RoleId", "CreatedAt") VALUES (1, 1, 1, '2026-01-01T12:00:00Z');
INSERT INTO "Categories" ("Id", "Name", "Level", "CreatedAt") OVERRIDING SYSTEM VALUE VALUES
  (1, 'Mercearia', 'Department', '2026-01-01T12:00:00Z');
INSERT INTO "Products" ("Id", "Barcode", "Name", "Brand", "Type", "CategoryId", "CreatedAt", "IsDeleted", "DeletedAt")
  OVERRIDING SYSTEM VALUE VALUES
  (1, '7890000000017', 'Refrigerante', 'Boa', 'Unit', 1, '2026-01-01T12:00:00Z', false, NULL),
  (2, '7890000000024', 'Queijo', NULL, 'Kg', NULL, '2026-01-01T12:00:00Z', false, NULL),
  -- Excluído, com o mesmo código do refrigerante: continua no histórico.
  (3, '7890000000017', 'Refrigerante antigo', 'Boa', 'Unit', 1, '2025-01-01T12:00:00Z', true, '2025-12-01T12:00:00Z');
INSERT INTO "Orders" ("Id", "CompanyId", "UserId", "Amount", "Status", "CreatedAt", "PaidAt", "CanceledAt", "CancelReason")
  OVERRIDING SYSTEM VALUE VALUES
  (1, 1, 1, 48.21, 'Approved', '2026-03-10T13:00:00Z', '2026-03-10T13:05:00Z', NULL, NULL),
  (2, 1, 1, 100.00, 'Approved', '2026-04-02T15:00:00Z', '2026-04-02T15:01:00Z', NULL, NULL),
  (3, 1, 1, 9.90, 'Canceled', '2026-04-03T15:00:00Z', '2026-04-03T15:01:00Z', '2026-04-03T16:00:00Z', 'Engano'),
  (4, 1, 1, 19.80, 'Pending', '2026-04-04T15:00:00Z', NULL, NULL, NULL);
INSERT INTO "OrderItems" ("Id", "OrderId", "ProductId", "Quantity", "UnitPrice", "Discount", "UnitRealCost", "UnitNetCost", "CreatedAt")
  OVERRIDING SYSTEM VALUE VALUES
  (1, 1, 1, 3, 9.90, 0.70, 5.0000, 4.5000, '2026-03-10T13:00:00Z'),
  -- 0,375 kg a 45,90 arredonda para 17,21 (17,2125).
  (2, 1, 2, 0.375, 45.90, 0, 28.0000, 25.3333, '2026-03-10T13:00:00Z'),
  (3, 1, 3, 1, 8.00, 6.00, NULL, NULL, '2026-03-10T13:00:00Z'),
  (4, 2, 1, 12, 8.34, 0.08, 5.0000, 4.5000, '2026-04-02T15:00:00Z'),
  (5, 3, 1, 1, 9.90, 0, 5.0000, 4.5000, '2026-04-03T15:00:00Z'),
  (6, 4, 1, 2, 9.90, 0, NULL, NULL, '2026-04-04T15:00:00Z');
INSERT INTO "OrderPayments" ("OrderId", "PaymentMethod", "Amount", "ReceivedAmount", "CreatedAt") VALUES
  (1, 'Cash', 48.21, 50.00, '2026-03-10T13:05:00Z'),
  (2, 'Pix', 100.00, 100.00, '2026-04-02T15:01:00Z'),
  (3, 'DebitCard', 9.90, 9.90, '2026-04-03T15:01:00Z');
INSERT INTO "Devolutions" ("Id", "OrderId", "CompanyId", "UserId", "Reason", "CreatedAt") OVERRIDING SYSTEM VALUE VALUES
  (1, 2, 1, 1, 'Sobrou', '2026-04-05T12:00:00Z');
INSERT INTO "DevolutionItems" ("Id", "DevolutionId", "OrderItemId", "Quantity", "ReturnToStock", "RefundAmount", "Status", "CreatedAt")
  OVERRIDING SYSTEM VALUE VALUES
  (1, 1, 4, 3, true, 25.00, 'Approved', '2026-04-05T12:00:00Z'),
  (2, 1, 4, 2, false, 16.67, 'Approved', '2026-04-05T12:00:00Z');

-- Compras da versão anterior à entrada com nota: continuam na lista com os mesmos valores.
INSERT INTO "Suppliers" ("Id", "Name", "Cnpj", "Phone", "Email", "CreatedAt", "IsDisabled") OVERRIDING SYSTEM VALUE VALUES
  (1, 'Distribuidora Antiga', '11222333000181', '11999998888', 'contato@exemplo.com', '2026-01-01T12:00:00Z', false);
INSERT INTO "SuppliersPurchasing" ("Id", "CompanyId", "SupplierId", "ProductId", "UserId", "Quantity", "UnitPrice",
  "Discount", "Freight", "AddedTaxes", "RecoverableTaxes", "CreatedAt") OVERRIDING SYSTEM VALUE VALUES
  (1, 1, 1, 1, 1, 24, 4.95, 3.80, 10.00, 5.40, 12.01, '2026-02-10T14:00:00Z'),
  (2, 1, 1, 2, 1, 2.375, 28.90, 0, 0, 0, 0, '2026-02-11T14:00:00Z');

-- Os próximos cadastros continuam depois dos Ids fixos.
SELECT setval(pg_get_serial_sequence('"Products"', 'Id'), 100);
