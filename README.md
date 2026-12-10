# SaigonBite OFDH – Team F79

C# WinForms (.NET 8) + SQL Server. Three layers: Views → Controllers → Domain / Services → DataAccess.
Use cases: UC4 Track an order (524H0027), UC7 Confirm or reject an incoming order (524H0019), UC13 Manage hubs and kitchen capacity (524H0019), UC16 Produce management reports (524H0027).

## Run
1. Open `Database/SaigonBite.sql` in SQL Server Management Studio (or the SQL Server Object Explorer in Visual Studio) and execute it. It creates `SaigonBiteDB`, 14 tables and sample data.
   **Warning:** the script first drops any existing `SaigonBiteDB`. Running it again resets the database and deletes all test data (new hubs, decisions, status changes).
2. Open `SaigonBite.sln` in Visual Studio 2022 (workload ".NET desktop development").
3. The default connection string in `src/SaigonBite.App/Common/AppSettings.cs` uses LocalDB with Windows authentication:
   `Server=(localdb)\MSSQLLocalDB;Database=SaigonBiteDB;Trusted_Connection=True;TrustServerCertificate=True;`
   Run the script on the same instance. If you use another instance, change `Server=` only,
   for example `Server=.\SQLEXPRESS` (SQL Server Express) or `Server=localhost` (default instance).
4. Build and run (F5). NuGet restores `Microsoft.Data.SqlClient`.

The window scales to the screen (design size 1536 × 1024). The sample orders are dated November 2026, so choose 01/11/2026 – 30/11/2026 in the report filter. Use the VI | EN switch in the header or on the sign-in screen to change language.

## Sample accounts (password for all: `Saigon@123`)
| Email | Role | Opens |
|---|---|---|
| an.nguyen@example.com | Customer C001 | My Orders (UC4) |
| emma.wilson@example.com | Customer C002 (tourist, English) | My Orders (UC4) |
| khoa.le@saigonbite.vn | Kitchen staff K001, hub H01 | Incoming Orders (UC7) |
| ha.pham@saigonbite.vn | Kitchen staff K002, hub H02 | Incoming Orders (UC7) |
| bao.hoang@saigonbite.vn | Admin A001 | Hub Management (UC13) |
| mai.ngo@saigonbite.vn | Manager M001 | Management Reports (UC16) |
| binh.tran@example.com, huy.vo@saigonbite.vn, tam.bui@saigonbite.vn | Deactivated (A20) | Sign-in refused |

## Demo scenarios
| UC | Scenario | Expected |
|---|---|---|
| UC7 | K001 accepts O007 | O007 becomes Accepted; C001 sees it in UC4 |
| UC7 | K001 rejects O008 with a reason | O008 Rejected; C002 gets a notice (bell) and sees the reason in UC4 |
| UC7 | K001 rejects O016 (customer C003 is deactivated) | O016 Rejected; "Notice not sent" warning; failure logged in `NotificationFailures` (A18) |
| UC13 | Delete H06 | Deleted (no history, no staff) |
| UC13 | Delete H01 | Refused: order history |
| UC13 | Archive H03 | Refused: unfinished order O011 (stays Closing) |
| UC13 | Archive H04 | Archived, history kept |
| UC13 | Edit H05 | Disabled: archived hubs are read-only |
| UC16 | Sales, Nov 2026, All Hubs | Gross 870,000; Discounts 50,000; Sales refunds 20,000; Net 800,000; Other refunds 75,000 |
| UC16 | Delivery Performance, Nov 2026 | 6 delivered, 1 failed, 85.7 %, average 29.6 min (O015 excluded: invalid timestamps) |
| UC4 | C001 opens O007 / another customer's order ID | Details shown / neutral "not available" message |

## Packages (folders)
| Folder | Content |
|---|---|
| Views | LoginView, PortalForm, MyOrdersView (UC4), IncomingOrdersView (UC7), HubManagementView (UC13), ManagementReportView (UC16) |
| Views/Controls | Drawing and input controls, labels (VI/EN), charts, dialogs |
| Controllers | LoginController, TrackOrderController, KitchenDecisionController, HubManagementController, ReportController, ProfileController, AccessGuard |
| Services | ReportCalculator, ReportRequest, Report, ReportFigure, ReportTypes, NotificationService |
| Domain | User, Customer, KitchenStaff, Admin, Manager, Hub, HubData, Order, OrderItem, OrderStatusChange, KitchenDecision, Payment, Delivery |
| DataAccess | OrderRepository, HubRepository, KitchenStaffRepository, PaymentRepository, DeliveryRepository, UserRepository, NotificationLogRepository, CustomerNotificationRepository |
| Common | AppSettings, Session, Lang, PasswordHasher, exceptions |
| Assets | Images and icons taken from the team's UI mockups |

## Additions to the Part 2 design (record in Sections 4.1 and 4.3.1)
- `Users.PasswordHash` (PBKDF2-SHA256) for email + password sign-in.
- `Hubs.Phone`, `Email`, `Description`, `ImagePath` and `Orders.Note` to match the UI design.
- `CustomerNotifications` (rejection notices) and `NotificationFailures` (A18 failure log).
- My profile dialog (any signed-in user): change display name, password and picture. Pictures are saved in `Avatars/{UserId}.png` next to the program; no database change.
- Item Availability (UC9), Vouchers (UC15) and Menu & Brands (UC14) appear in the menu but show an out-of-scope page.
