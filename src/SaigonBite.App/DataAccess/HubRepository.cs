using Microsoft.Data.SqlClient;
using SaigonBite.Domain;

namespace SaigonBite.DataAccess
{
    public class HubRepository
    {
        private const string Select =
            "SELECT HubId, Name, Address, Status, KitchenCapacity, Phone, Email, Description, ImagePath FROM Hubs ";

        public List<Hub> FindAll()
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, Select + "ORDER BY HubId");
                using SqlDataReader reader = command.ExecuteReader();
                List<Hub> hubs = new List<Hub>();

                while (reader.Read())
                {
                    hubs.Add(Map(reader));
                }

                return hubs;
            });
        }

        public Hub? FindById(string hubId)
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, Select + "WHERE HubId = @id", ("@id", hubId));
                using SqlDataReader reader = command.ExecuteReader();
                return reader.Read() ? Map(reader) : null;
            });
        }

        public string NextHubId()
        {
            return Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, "SELECT HubId FROM Hubs");
                using SqlDataReader reader = command.ExecuteReader();
                int max = 0;

                while (reader.Read())
                {
                    string id = reader.GetString(0);

                    if (id.Length > 1 && int.TryParse(id.Substring(1), out int number) && number > max)
                    {
                        max = number;
                    }
                }

                return "H" + (max + 1).ToString("00");
            });
        }

        public void Insert(Hub hub)
        {
            if (string.IsNullOrWhiteSpace(hub.HubId))
            {
                hub.HubId = NextHubId();
            }

            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "INSERT INTO Hubs (HubId, Name, Address, Status, KitchenCapacity, Phone, Email, Description, ImagePath) " +
                    "VALUES (@id, @name, @address, @status, @capacity, @phone, @email, @description, @image)",
                    Parameters(hub));
                command.ExecuteNonQuery();
            });
        }

        public void Update(Hub hub)
        {
            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection,
                    "UPDATE Hubs SET Name = @name, Address = @address, Status = @status, KitchenCapacity = @capacity, " +
                    "Phone = @phone, Email = @email, Description = @description, ImagePath = @image WHERE HubId = @id",
                    Parameters(hub));
                command.ExecuteNonQuery();
            });
        }

        public void Delete(string hubId)
        {
            Db.Run(connection =>
            {
                using SqlCommand command = Db.Command(connection, "DELETE FROM Hubs WHERE HubId = @id", ("@id", hubId));
                command.ExecuteNonQuery();
            });
        }

        private static (string, object?)[] Parameters(Hub hub)
        {
            return new (string, object?)[]
            {
                ("@id", hub.HubId),
                ("@name", hub.Name),
                ("@address", hub.Address),
                ("@status", hub.Status.ToString()),
                ("@capacity", hub.KitchenCapacity),
                ("@phone", hub.Phone),
                ("@email", hub.Email),
                ("@description", hub.Description),
                ("@image", hub.ImagePath)
            };
        }

        private static Hub Map(SqlDataReader reader)
        {
            return new Hub
            {
                HubId = Db.Str(reader, "HubId"),
                Name = Db.Str(reader, "Name"),
                Address = Db.Str(reader, "Address"),
                Status = Db.Enum<HubStatus>(reader, "Status"),
                KitchenCapacity = Db.Int(reader, "KitchenCapacity"),
                Phone = Db.NStr(reader, "Phone"),
                Email = Db.NStr(reader, "Email"),
                Description = Db.NStr(reader, "Description"),
                ImagePath = Db.NStr(reader, "ImagePath")
            };
        }
    }
}
