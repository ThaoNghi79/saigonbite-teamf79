using Microsoft.Data.SqlClient;
using SaigonBite.Domain;

namespace SaigonBite.DataAccess
{
    public class KitchenStaffRepository
    {
        public KitchenStaff? FindById(string staffId)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "SELECT u.UserId, u.Name, u.Email, u.PasswordHash, u.IsActive, k.HubId, h.Name AS HubName " +
                    "FROM KitchenStaff k JOIN Users u ON u.UserId = k.UserId JOIN Hubs h ON h.HubId = k.HubId " +
                    "WHERE k.UserId = @id",
                    ("@id", staffId));
                using SqlDataReader reader = command.ExecuteReader();

                if (!reader.Read())
                {
                    return null;
                }

                return new KitchenStaff
                {
                    UserId = Db.Str(reader, "UserId"),
                    Name = Db.Str(reader, "Name"),
                    Email = Db.Str(reader, "Email"),
                    PasswordHash = Db.Str(reader, "PasswordHash"),
                    IsActive = Db.Bool(reader, "IsActive"),
                    HubId = Db.Str(reader, "HubId"),
                    HubName = Db.Str(reader, "HubName")
                };
            });
        }

        public int CountByHub(string hubId)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, "SELECT COUNT(*) FROM KitchenStaff WHERE HubId = @hub", ("@hub", hubId));
                return (int)command.ExecuteScalar();
            });
        }
    }
}
