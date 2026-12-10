IF DB_ID(N'SaigonBiteDB') IS NOT NULL
BEGIN
    ALTER DATABASE SaigonBiteDB SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE SaigonBiteDB;
END
GO

CREATE DATABASE SaigonBiteDB;
GO

USE SaigonBiteDB;
GO

CREATE TABLE Users (
    UserId VARCHAR(10) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Email VARCHAR(100) NOT NULL,
    PasswordHash VARCHAR(200) NOT NULL,
    Role VARCHAR(20) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT 1,
    CONSTRAINT PK_Users PRIMARY KEY (UserId),
    CONSTRAINT UQ_Users_Email UNIQUE (Email),
    CONSTRAINT CK_Users_Role CHECK (Role IN ('Customer', 'KitchenStaff', 'Admin', 'Manager'))
);
GO

CREATE TABLE Hubs (
    HubId VARCHAR(10) NOT NULL,
    Name NVARCHAR(100) NOT NULL,
    Address NVARCHAR(200) NOT NULL,
    Status VARCHAR(10) NOT NULL CONSTRAINT DF_Hubs_Status DEFAULT 'Active',
    KitchenCapacity INT NOT NULL,
    Phone VARCHAR(20) NULL,
    Email VARCHAR(100) NULL,
    Description NVARCHAR(200) NULL,
    ImagePath NVARCHAR(260) NULL,
    CONSTRAINT PK_Hubs PRIMARY KEY (HubId),
    CONSTRAINT CK_Hubs_Status CHECK (Status IN ('Active', 'Closing', 'Archived')),
    CONSTRAINT CK_Hubs_KitchenCapacity CHECK (KitchenCapacity > 0)
);
GO

CREATE TABLE Customers (
    UserId VARCHAR(10) NOT NULL,
    Phone VARCHAR(20) NULL,
    PreferredLanguage VARCHAR(2) NOT NULL CONSTRAINT DF_Customers_PreferredLanguage DEFAULT 'vi',
    CONSTRAINT PK_Customers PRIMARY KEY (UserId),
    CONSTRAINT FK_Customers_Users FOREIGN KEY (UserId) REFERENCES Users (UserId),
    CONSTRAINT CK_Customers_PreferredLanguage CHECK (PreferredLanguage IN ('vi', 'en'))
);
GO

CREATE TABLE KitchenStaff (
    UserId VARCHAR(10) NOT NULL,
    HubId VARCHAR(10) NOT NULL,
    CONSTRAINT PK_KitchenStaff PRIMARY KEY (UserId),
    CONSTRAINT FK_KitchenStaff_Users FOREIGN KEY (UserId) REFERENCES Users (UserId),
    CONSTRAINT FK_KitchenStaff_Hubs FOREIGN KEY (HubId) REFERENCES Hubs (HubId)
);
GO

CREATE TABLE Admins (
    UserId VARCHAR(10) NOT NULL,
    CONSTRAINT PK_Admins PRIMARY KEY (UserId),
    CONSTRAINT FK_Admins_Users FOREIGN KEY (UserId) REFERENCES Users (UserId)
);
GO

CREATE TABLE Managers (
    UserId VARCHAR(10) NOT NULL,
    CONSTRAINT PK_Managers PRIMARY KEY (UserId),
    CONSTRAINT FK_Managers_Users FOREIGN KEY (UserId) REFERENCES Users (UserId)
);
GO

CREATE TABLE Orders (
    OrderId VARCHAR(10) NOT NULL,
    CustomerId VARCHAR(10) NOT NULL,
    HubId VARCHAR(10) NOT NULL,
    PlacedAt DATETIME2(0) NOT NULL,
    Status VARCHAR(20) NOT NULL,
    DeliveryAddress NVARCHAR(200) NOT NULL,
    Note NVARCHAR(200) NULL,
    Subtotal DECIMAL(12, 2) NOT NULL,
    DeliveryFee DECIMAL(12, 2) NOT NULL,
    DiscountAmount DECIMAL(12, 2) NOT NULL CONSTRAINT DF_Orders_DiscountAmount DEFAULT 0,
    TotalAmount DECIMAL(12, 2) NOT NULL,
    CONSTRAINT PK_Orders PRIMARY KEY (OrderId),
    CONSTRAINT FK_Orders_Customers FOREIGN KEY (CustomerId) REFERENCES Customers (UserId),
    CONSTRAINT FK_Orders_Hubs FOREIGN KEY (HubId) REFERENCES Hubs (HubId),
    CONSTRAINT CK_Orders_Status CHECK (Status IN ('Pending', 'Accepted', 'Preparing', 'Ready', 'PickedUp', 'Delivered', 'DeliveryFailed', 'Rejected', 'Cancelled')),
    CONSTRAINT CK_Orders_Amounts CHECK (Subtotal >= 0 AND DeliveryFee >= 0 AND DiscountAmount >= 0 AND TotalAmount = Subtotal + DeliveryFee - DiscountAmount)
);
GO

CREATE TABLE OrderItems (
    OrderId VARCHAR(10) NOT NULL,
    LineNumber INT NOT NULL,
    ItemName NVARCHAR(100) NOT NULL,
    Quantity INT NOT NULL,
    UnitPrice DECIMAL(12, 2) NOT NULL,
    CONSTRAINT PK_OrderItems PRIMARY KEY (OrderId, LineNumber),
    CONSTRAINT FK_OrderItems_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId),
    CONSTRAINT CK_OrderItems_Quantity CHECK (Quantity > 0),
    CONSTRAINT CK_OrderItems_UnitPrice CHECK (UnitPrice >= 0)
);
GO

CREATE TABLE OrderStatusChanges (
    StatusChangeId INT IDENTITY(1, 1) NOT NULL,
    OrderId VARCHAR(10) NOT NULL,
    Status VARCHAR(20) NOT NULL,
    ChangedAt DATETIME2(0) NOT NULL,
    CONSTRAINT PK_OrderStatusChanges PRIMARY KEY (StatusChangeId),
    CONSTRAINT FK_OrderStatusChanges_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId),
    CONSTRAINT CK_OrderStatusChanges_Status CHECK (Status IN ('Pending', 'Accepted', 'Preparing', 'Ready', 'PickedUp', 'Delivered', 'DeliveryFailed', 'Rejected', 'Cancelled'))
);
GO

CREATE TABLE KitchenDecisions (
    OrderId VARCHAR(10) NOT NULL,
    StaffId VARCHAR(10) NOT NULL,
    Decision VARCHAR(10) NOT NULL,
    DecidedAt DATETIME2(0) NOT NULL,
    Reason NVARCHAR(200) NULL,
    CONSTRAINT PK_KitchenDecisions PRIMARY KEY (OrderId),
    CONSTRAINT FK_KitchenDecisions_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId),
    CONSTRAINT FK_KitchenDecisions_KitchenStaff FOREIGN KEY (StaffId) REFERENCES KitchenStaff (UserId),
    CONSTRAINT CK_KitchenDecisions_Decision CHECK (Decision IN ('Accepted', 'Rejected'))
);
GO

CREATE TABLE Payments (
    OrderId VARCHAR(10) NOT NULL,
    Method VARCHAR(20) NOT NULL,
    PaymentStatus VARCHAR(10) NOT NULL,
    RefundStatus VARCHAR(20) NOT NULL CONSTRAINT DF_Payments_RefundStatus DEFAULT 'None',
    Amount DECIMAL(12, 2) NOT NULL,
    RefundedAmount DECIMAL(12, 2) NULL,
    RefundedAt DATETIME2(0) NULL,
    CONSTRAINT PK_Payments PRIMARY KEY (OrderId),
    CONSTRAINT FK_Payments_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId),
    CONSTRAINT CK_Payments_Method CHECK (Method IN ('OnlinePayment', 'COD')),
    CONSTRAINT CK_Payments_PaymentStatus CHECK (PaymentStatus IN ('Awaiting', 'Paid', 'Failed')),
    CONSTRAINT CK_Payments_RefundStatus CHECK (RefundStatus IN ('None', 'RefundRequired', 'Refunded')),
    CONSTRAINT CK_Payments_RefundedAmount CHECK (RefundedAmount IS NULL OR (RefundedAmount >= 0 AND RefundedAmount <= Amount))
);
GO

CREATE TABLE Deliveries (
    OrderId VARCHAR(10) NOT NULL,
    PickedUpAt DATETIME2(0) NOT NULL,
    CompletedAt DATETIME2(0) NULL,
    Outcome VARCHAR(10) NULL,
    FailureReason NVARCHAR(200) NULL,
    CONSTRAINT PK_Deliveries PRIMARY KEY (OrderId),
    CONSTRAINT FK_Deliveries_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId),
    CONSTRAINT CK_Deliveries_Outcome CHECK (Outcome IS NULL OR Outcome IN ('Delivered', 'Failed'))
);
GO

CREATE TABLE NotificationFailures (
    FailureId INT IDENTITY(1, 1) NOT NULL,
    OrderId VARCHAR(10) NOT NULL,
    FailedAt DATETIME2(0) NOT NULL,
    Reason NVARCHAR(200) NULL,
    CONSTRAINT PK_NotificationFailures PRIMARY KEY (FailureId),
    CONSTRAINT FK_NotificationFailures_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId)
);
GO

CREATE TABLE CustomerNotifications (
    NotificationId INT IDENTITY(1, 1) NOT NULL,
    CustomerId VARCHAR(10) NOT NULL,
    OrderId VARCHAR(10) NOT NULL,
    Reason NVARCHAR(200) NULL,
    CreatedAt DATETIME2(0) NOT NULL,
    CONSTRAINT PK_CustomerNotifications PRIMARY KEY (NotificationId),
    CONSTRAINT FK_CustomerNotifications_Customers FOREIGN KEY (CustomerId) REFERENCES Customers (UserId),
    CONSTRAINT FK_CustomerNotifications_Orders FOREIGN KEY (OrderId) REFERENCES Orders (OrderId)
);
GO

CREATE INDEX IX_Orders_CustomerId ON Orders (CustomerId);
CREATE INDEX IX_Orders_HubId_Status ON Orders (HubId, Status);
CREATE INDEX IX_Orders_PlacedAt ON Orders (PlacedAt);
CREATE INDEX IX_OrderStatusChanges_OrderId ON OrderStatusChanges (OrderId, ChangedAt);
CREATE INDEX IX_KitchenStaff_HubId ON KitchenStaff (HubId);
GO

INSERT INTO Hubs (HubId, Name, Address, Status, KitchenCapacity, Phone, Email, Description, ImagePath) VALUES
('H01', N'Hub Q.1', N'12 Nguyễn Huệ, Quận 1, TP.HCM', 'Active', 6, '028 3821 1001', 'hub.q1@saigonbite.vn', N'Hub chính tại Quận 1, phục vụ nhiều thương hiệu ảo.', 'p_hub_q1.png'),
('H02', N'Hub Q.3', N'45 Võ Văn Tần, Quận 3, TP.HCM', 'Active', 3, '028 3930 2002', 'hub.q3@saigonbite.vn', N'Hub khu trung tâm, phục vụ văn phòng và khách sạn.', 'p_hub_q3.png'),
('H03', N'Hub Q.7', N'210 Nguyễn Thị Thập, Quận 7, TP.HCM', 'Closing', 4, '028 3775 3003', 'hub.q7@saigonbite.vn', N'Hub đang ngừng nhận đơn mới để chuẩn bị đóng.', 'p_hub_q7.png'),
('H04', N'Hub Q.10', N'Sư Vạn Hạnh, Phường 12, Quận 10, TP.HCM', 'Closing', 4, '028 3862 7788', 'hub.q10@saigonbite.vn', N'Hub tại Quận 10, phục vụ các thương hiệu ảo của SaigonBite.', 'p_hub_q10.png'),
('H05', N'Hub Tân Bình', N'31 Cộng Hòa, Phường 4, Tân Bình, TP.HCM', 'Archived', 3, '028 3811 5005', 'hub.tanbinh@saigonbite.vn', N'Hub đã lưu trữ, giữ lại lịch sử đơn hàng.', NULL),
('H06', N'Hub Gò Vấp', N'150 Quang Trung, Phường 10, Gò Vấp, TP.HCM', 'Active', 5, '028 3894 6006', 'hub.govap@saigonbite.vn', N'Hub mới, chưa có đơn hàng và nhân viên.', NULL);
GO

INSERT INTO Users (UserId, Name, Email, PasswordHash, Role, IsActive) VALUES
('C001', N'Nguyễn Văn An', 'an.nguyen@example.com', '100000.MVtuigZSrlduUpTvQPlm3w==.9msDTspfxpZDVXUiEWKx3T+PjN3zt8fE5RPhMfVpsj0=', 'Customer', 1),
('C002', N'Emma Wilson', 'emma.wilson@example.com', '100000.nNtoEUoy+WrBQEq9Z+TfMg==.9D04McCvStQ95vUXKEqwmuotLfRbjd7n5R1mAhf1gTw=', 'Customer', 1),
('C003', N'Trần Thị Bình', 'binh.tran@example.com', '100000.sNGmpmyiJ+U1SSFd/lBG+A==.YU8u+UBjkmq/FwRyn75saMyKsNem7wrbaLbHNQ7SBpQ=', 'Customer', 0),
('K001', N'Lê Minh Khoa', 'khoa.le@saigonbite.vn', '100000.TrDRgv3UlVu1hVhMRaIkkA==.25UxqUTqOPIdI1mmqNBFTk0gdolaPJ1LF5K9XdfxEIE=', 'KitchenStaff', 1),
('K002', N'Phạm Thu Hà', 'ha.pham@saigonbite.vn', '100000.OAktNorJpZb1sCTxeaXNEA==.3PU7ibqagvFkm7eiz2KTcmBX/4MbHpvYuto8y2/8UoA=', 'KitchenStaff', 1),
('K003', N'Võ Quốc Huy', 'huy.vo@saigonbite.vn', '100000.1hNgh9jLhtahLcr1YRfEWA==.JDKm2N7Vkp+ZNnJyf2WErEwmTqFNlp53pT1U16mVhNE=', 'KitchenStaff', 0),
('K004', N'Đặng Ngọc Lan', 'lan.dang@saigonbite.vn', '100000.CJkd6GSkrbytU0AfaHSZNw==.pwcdUYbjdNCt9GMTXvPqCSYSdH78olnvi9YB0Z47qYQ=', 'KitchenStaff', 1),
('A001', N'Hoàng Gia Bảo', 'bao.hoang@saigonbite.vn', '100000.48o20m1BoroQMGELk3GD3A==.AhFBUbHN84JYTeyoO6K4cYTFDyQrzcRdMbGR0GCcL/I=', 'Admin', 1),
('A002', N'Bùi Thanh Tâm', 'tam.bui@saigonbite.vn', '100000.+5drjo0S/09h9RbzbPm9sw==.4ZuOqPtEZ/ljU9o3oy0lyMF4gtz/SessB3yj+hLOCYc=', 'Admin', 0),
('M001', N'Ngô Thị Mai', 'mai.ngo@saigonbite.vn', '100000.ViEDch6aFMKcrvsRUceb7A==.t/pK+rqqvubTnedW3prWALWG2+RTLVtBjze1+GinNeU=', 'Manager', 1);
GO

INSERT INTO Customers (UserId, Phone, PreferredLanguage) VALUES
('C001', '0901234567', 'vi'),
('C002', NULL, 'en'),
('C003', '0912345678', 'vi');
GO

INSERT INTO KitchenStaff (UserId, HubId) VALUES
('K001', 'H01'),
('K002', 'H02'),
('K003', 'H01'),
('K004', 'H03');
GO

INSERT INTO Admins (UserId) VALUES
('A001'),
('A002');
GO

INSERT INTO Managers (UserId) VALUES
('M001');
GO

INSERT INTO Orders (OrderId, CustomerId, HubId, PlacedAt, Status, DeliveryAddress, Note, Subtotal, DeliveryFee, DiscountAmount, TotalAmount) VALUES
('O001', 'C001', 'H01', '2026-11-20 11:00:00', 'Delivered', N'25 Lê Lợi, Quận 1', NULL, 120000, 15000, 0, 135000),
('O002', 'C002', 'H01', '2026-11-21 12:00:00', 'Delivered', N'Rex Hotel, 141 Nguyễn Huệ, Quận 1', NULL, 200000, 20000, 30000, 190000),
('O003', 'C001', 'H02', '2026-11-22 18:00:00', 'Delivered', N'25 Lê Lợi, Quận 1', NULL, 150000, 15000, 0, 165000),
('O004', 'C002', 'H02', '2026-11-23 19:00:00', 'DeliveryFailed', N'Rex Hotel, 141 Nguyễn Huệ, Quận 1', NULL, 90000, 15000, 0, 105000),
('O005', 'C001', 'H01', '2026-11-24 12:10:00', 'Rejected', N'25 Lê Lợi, Quận 1', NULL, 80000, 15000, 0, 95000),
('O006', 'C002', 'H02', '2026-11-25 11:00:00', 'Cancelled', N'Rex Hotel, 141 Nguyễn Huệ, Quận 1', NULL, 60000, 15000, 0, 75000),
('O007', 'C001', 'H01', '2026-11-29 10:30:00', 'Pending', N'25 Lê Lợi, Quận 1', N'Không hành, thêm chanh.', 110000, 15000, 0, 125000),
('O008', 'C002', 'H01', '2026-11-29 10:40:00', 'Pending', N'Rex Hotel, 141 Nguyễn Huệ, Quận 1', N'Giao trước 11 giờ.', 175000, 20000, 25000, 170000),
('O009', 'C001', 'H01', '2026-11-29 10:00:00', 'Accepted', N'25 Lê Lợi, Quận 1', NULL, 70000, 15000, 0, 85000),
('O010', 'C002', 'H01', '2026-11-29 09:45:00', 'Preparing', N'Rex Hotel, 141 Nguyễn Huệ, Quận 1', NULL, 130000, 15000, 0, 145000),
('O011', 'C001', 'H03', '2026-11-27 18:00:00', 'Ready', N'1 Võ Văn Ngân, Thủ Đức', NULL, 95000, 15000, 0, 110000),
('O012', 'C002', 'H04', '2026-11-18 12:00:00', 'Delivered', N'Crescent Mall, Quận 7', NULL, 100000, 15000, 0, 115000),
('O013', 'C001', 'H05', '2026-11-10 19:00:00', 'Delivered', N'25 Lê Lợi, Quận 1', NULL, 140000, 20000, 20000, 140000),
('O014', 'C001', 'H02', '2026-11-29 11:00:00', 'Pending', N'25 Lê Lợi, Quận 1', NULL, 85000, 15000, 0, 100000),
('O015', 'C002', 'H02', '2026-11-26 12:00:00', 'Delivered', N'Rex Hotel, 141 Nguyễn Huệ, Quận 1', NULL, 60000, 15000, 0, 75000),
('O016', 'C003', 'H01', '2026-11-29 10:50:00', 'Pending', N'7 Lý Tự Trọng, Quận 1', NULL, 55000, 15000, 0, 70000);
GO

INSERT INTO OrderItems (OrderId, LineNumber, ItemName, Quantity, UnitPrice) VALUES
('O001', 1, N'Cơm tấm sườn bì chả', 2, 45000),
('O001', 2, N'Chè ba màu', 1, 30000),
('O002', 1, N'Phở bò tái', 2, 65000),
('O002', 2, N'Gỏi cuốn tôm thịt', 2, 35000),
('O003', 1, N'Bún bò Huế', 2, 60000),
('O003', 2, N'Chè ba màu', 1, 30000),
('O004', 1, N'Bánh mì thịt', 3, 30000),
('O005', 1, N'Bò lúc lắc', 1, 80000),
('O006', 1, N'Bánh xèo', 1, 60000),
('O007', 1, N'Phở bò', 1, 65000),
('O007', 2, N'Cà phê sữa đá', 1, 25000),
('O007', 3, N'Bánh mì thịt', 1, 20000),
('O008', 1, N'Lẩu Thái mini', 1, 175000),
('O009', 1, N'Hủ tiếu Nam Vang', 1, 70000),
('O010', 1, N'Bún chả Hà Nội', 2, 65000),
('O011', 1, N'Mì Quảng', 1, 55000),
('O011', 2, N'Sinh tố bơ', 1, 40000),
('O012', 1, N'Cơm chiên Dương Châu', 2, 50000),
('O013', 1, N'Cá kho tộ', 2, 70000),
('O014', 1, N'Bánh canh cua', 1, 85000),
('O015', 1, N'Bánh mì chả cá', 2, 30000),
('O016', 1, N'Bún bò Huế', 1, 55000);
GO

INSERT INTO OrderStatusChanges (OrderId, Status, ChangedAt) VALUES
('O001', 'Pending', '2026-11-20 11:00:00'),
('O001', 'Accepted', '2026-11-20 11:03:00'),
('O001', 'Preparing', '2026-11-20 11:05:00'),
('O001', 'Ready', '2026-11-20 11:25:00'),
('O001', 'PickedUp', '2026-11-20 11:30:00'),
('O001', 'Delivered', '2026-11-20 11:55:00'),
('O002', 'Pending', '2026-11-21 12:00:00'),
('O002', 'Accepted', '2026-11-21 12:04:00'),
('O002', 'Preparing', '2026-11-21 12:06:00'),
('O002', 'Ready', '2026-11-21 12:30:00'),
('O002', 'PickedUp', '2026-11-21 12:35:00'),
('O002', 'Delivered', '2026-11-21 13:05:00'),
('O003', 'Pending', '2026-11-22 18:00:00'),
('O003', 'Accepted', '2026-11-22 18:02:00'),
('O003', 'Preparing', '2026-11-22 18:05:00'),
('O003', 'Ready', '2026-11-22 18:30:00'),
('O003', 'PickedUp', '2026-11-22 18:35:00'),
('O003', 'Delivered', '2026-11-22 19:10:00'),
('O004', 'Pending', '2026-11-23 19:00:00'),
('O004', 'Accepted', '2026-11-23 19:03:00'),
('O004', 'Preparing', '2026-11-23 19:05:00'),
('O004', 'Ready', '2026-11-23 19:25:00'),
('O004', 'PickedUp', '2026-11-23 19:30:00'),
('O004', 'DeliveryFailed', '2026-11-23 20:10:00'),
('O005', 'Pending', '2026-11-24 12:10:00'),
('O005', 'Rejected', '2026-11-24 12:15:00'),
('O006', 'Pending', '2026-11-25 11:00:00'),
('O006', 'Cancelled', '2026-11-25 11:05:00'),
('O007', 'Pending', '2026-11-29 10:30:00'),
('O008', 'Pending', '2026-11-29 10:40:00'),
('O009', 'Pending', '2026-11-29 10:00:00'),
('O009', 'Accepted', '2026-11-29 10:04:00'),
('O010', 'Pending', '2026-11-29 09:45:00'),
('O010', 'Accepted', '2026-11-29 09:48:00'),
('O010', 'Preparing', '2026-11-29 09:50:00'),
('O011', 'Pending', '2026-11-27 18:00:00'),
('O011', 'Accepted', '2026-11-27 18:03:00'),
('O011', 'Preparing', '2026-11-27 18:05:00'),
('O011', 'Ready', '2026-11-27 18:30:00'),
('O012', 'Pending', '2026-11-18 12:00:00'),
('O012', 'Accepted', '2026-11-18 12:03:00'),
('O012', 'Preparing', '2026-11-18 12:05:00'),
('O012', 'Ready', '2026-11-18 12:25:00'),
('O012', 'PickedUp', '2026-11-18 12:30:00'),
('O012', 'Delivered', '2026-11-18 12:58:00'),
('O013', 'Pending', '2026-11-10 19:00:00'),
('O013', 'Accepted', '2026-11-10 19:02:00'),
('O013', 'Preparing', '2026-11-10 19:05:00'),
('O013', 'Ready', '2026-11-10 19:30:00'),
('O013', 'PickedUp', '2026-11-10 19:35:00'),
('O013', 'Delivered', '2026-11-10 20:05:00'),
('O014', 'Pending', '2026-11-29 11:00:00'),
('O015', 'Pending', '2026-11-26 12:00:00'),
('O015', 'Accepted', '2026-11-26 12:02:00'),
('O015', 'Preparing', '2026-11-26 12:04:00'),
('O015', 'Ready', '2026-11-26 12:20:00'),
('O015', 'PickedUp', '2026-11-26 12:25:00'),
('O015', 'Delivered', '2026-11-26 12:50:00'),
('O016', 'Pending', '2026-11-29 10:50:00');
GO

INSERT INTO KitchenDecisions (OrderId, StaffId, Decision, DecidedAt, Reason) VALUES
('O001', 'K001', 'Accepted', '2026-11-20 11:03:00', NULL),
('O002', 'K001', 'Accepted', '2026-11-21 12:04:00', NULL),
('O003', 'K002', 'Accepted', '2026-11-22 18:02:00', NULL),
('O004', 'K002', 'Accepted', '2026-11-23 19:03:00', NULL),
('O005', 'K001', 'Rejected', '2026-11-24 12:15:00', N'Hết nguyên liệu: thịt bò'),
('O009', 'K001', 'Accepted', '2026-11-29 10:04:00', NULL),
('O010', 'K001', 'Accepted', '2026-11-29 09:48:00', NULL),
('O011', 'K004', 'Accepted', '2026-11-27 18:03:00', NULL),
('O012', 'K002', 'Accepted', '2026-11-18 12:03:00', NULL),
('O013', 'K001', 'Accepted', '2026-11-10 19:02:00', NULL),
('O015', 'K002', 'Accepted', '2026-11-26 12:02:00', NULL);
GO

INSERT INTO Payments (OrderId, Method, PaymentStatus, RefundStatus, Amount, RefundedAmount, RefundedAt) VALUES
('O001', 'COD', 'Paid', 'None', 135000, NULL, NULL),
('O002', 'OnlinePayment', 'Paid', 'Refunded', 190000, 20000, '2026-11-22 09:00:00'),
('O003', 'OnlinePayment', 'Paid', 'None', 165000, NULL, NULL),
('O004', 'COD', 'Awaiting', 'None', 105000, NULL, NULL),
('O005', 'OnlinePayment', 'Paid', 'RefundRequired', 95000, NULL, NULL),
('O006', 'OnlinePayment', 'Paid', 'Refunded', 75000, 75000, '2026-11-25 15:00:00'),
('O007', 'COD', 'Awaiting', 'None', 125000, NULL, NULL),
('O008', 'OnlinePayment', 'Paid', 'None', 170000, NULL, NULL),
('O009', 'COD', 'Awaiting', 'None', 85000, NULL, NULL),
('O010', 'OnlinePayment', 'Paid', 'None', 145000, NULL, NULL),
('O011', 'COD', 'Awaiting', 'None', 110000, NULL, NULL),
('O012', 'COD', 'Paid', 'None', 115000, NULL, NULL),
('O013', 'OnlinePayment', 'Paid', 'None', 140000, NULL, NULL),
('O014', 'COD', 'Awaiting', 'None', 100000, NULL, NULL),
('O015', 'COD', 'Paid', 'None', 75000, NULL, NULL),
('O016', 'COD', 'Awaiting', 'None', 70000, NULL, NULL);
GO

INSERT INTO Deliveries (OrderId, PickedUpAt, CompletedAt, Outcome, FailureReason) VALUES
('O001', '2026-11-20 11:30:00', '2026-11-20 11:55:00', 'Delivered', NULL),
('O002', '2026-11-21 12:35:00', '2026-11-21 13:05:00', 'Delivered', NULL),
('O003', '2026-11-22 18:35:00', '2026-11-22 19:10:00', 'Delivered', NULL),
('O004', '2026-11-23 19:30:00', '2026-11-23 20:10:00', 'Failed', N'Không liên lạc được khách hàng'),
('O012', '2026-11-18 12:30:00', '2026-11-18 12:58:00', 'Delivered', NULL),
('O013', '2026-11-10 19:35:00', '2026-11-10 20:05:00', 'Delivered', NULL),
('O015', '2026-11-26 12:25:00', '2026-11-26 12:20:00', 'Delivered', NULL);
GO

INSERT INTO CustomerNotifications (CustomerId, OrderId, Reason, CreatedAt) VALUES
('C001', 'O005', N'Hết nguyên liệu: thịt bò', '2026-11-24 12:15:00');
GO
