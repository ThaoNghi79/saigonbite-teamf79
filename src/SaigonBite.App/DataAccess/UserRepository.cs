using Microsoft.Data.SqlClient;
using SaigonBite.Domain;

namespace SaigonBite.DataAccess
{
    public class UserRepository
    {
        private const string Select =
            "SELECT u.UserId, u.Name, u.Email, u.PasswordHash, u.Role, u.IsActive, c.Phone, c.PreferredLanguage, k.HubId, h.Name AS HubName " +
            "FROM Users u " +
            "LEFT JOIN Customers c ON c.UserId = u.UserId " +
            "LEFT JOIN KitchenStaff k ON k.UserId = u.UserId " +
            "LEFT JOIN Hubs h ON h.HubId = k.HubId ";

        public User? FindById(string userId)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, Select + "WHERE u.UserId = @id", ("@id", userId));
                return ReadOne(command);
            });
        }

        public User? FindByEmail(string email)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, Select + "WHERE u.Email = @email", ("@email", email.Trim()));
                return ReadOne(command);
            });
        }

        public List<User> FindAll()
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, Select + "ORDER BY u.Role, u.UserId");
                using SqlDataReader reader = command.ExecuteReader();
                List<User> users = new List<User>();

                while (reader.Read())
                {
                    users.Add(Map(reader));
                }

                return users;
            });
        }

        public void UpdateName(string userId, string name)
        {
            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, "UPDATE Users SET Name = @name WHERE UserId = @id", ("@name", name), ("@id", userId));
                command.ExecuteNonQuery();
            });
        }

        public void UpdatePassword(string userId, string passwordHash)
        {
            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, "UPDATE Users SET PasswordHash = @hash WHERE UserId = @id", ("@hash", passwordHash), ("@id", userId));
                command.ExecuteNonQuery();
            });
        }

        private static User? ReadOne(SqlCommand command)
        {
            using SqlDataReader reader = command.ExecuteReader();
            return reader.Read() ? Map(reader) : null;
        }

        private static User Map(SqlDataReader reader)
        {
            UserRole role = Db.Enum<UserRole>(reader, "Role");

            User user = role switch
            {
                UserRole.Customer => new Customer
                {
                    Phone = Db.NStr(reader, "Phone"),
                    PreferredLanguage = Db.NStr(reader, "PreferredLanguage") ?? "vi"
                },
                UserRole.KitchenStaff => new KitchenStaff
                {
                    HubId = Db.NStr(reader, "HubId") ?? string.Empty,
                    HubName = Db.NStr(reader, "HubName") ?? string.Empty
                },
                UserRole.Admin => new Admin(),
                _ => new Manager()
            };

            user.UserId = Db.Str(reader, "UserId");
            user.Name = Db.Str(reader, "Name");
            user.Email = Db.Str(reader, "Email");
            user.PasswordHash = Db.Str(reader, "PasswordHash");
            user.IsActive = Db.Bool(reader, "IsActive");
            return user;
        }
    }
}
