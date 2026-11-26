using Microsoft.Data.SqlClient;

namespace Trackiefy.Helpers
{
    /// <summary>
    /// Centralized ADO.NET connection factory.
    /// Reads the connection string from appsettings.json via IConfiguration
    /// and provides fresh SqlConnection instances to repositories.
    /// 
    /// Why a helper instead of raw strings?  
    ///   • Single source of truth for the connection string.  
    ///   • Repositories never touch IConfiguration directly — clean separation.  
    ///   • Easy to swap to a different provider or add pooling diagnostics later.
    /// </summary>
    public class DbConnectionHelper
    {
        private readonly string _connectionString;

        public DbConnectionHelper(IConfiguration configuration)
        {
            _connectionString = configuration.GetConnectionString("TrackiefyDB")
                ?? throw new InvalidOperationException(
                    "Connection string 'TrackiefyDB' not found in appsettings.json.");
        }

        /// <summary>
        /// Returns a new closed SqlConnection. Callers are responsible for
        /// opening/closing it (using statement pattern).
        /// </summary>
        public SqlConnection CreateConnection()
        {
            return new SqlConnection(_connectionString);
        }
    }
}
