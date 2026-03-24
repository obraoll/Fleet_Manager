using System;
using System.Data.Common;
using System.Threading.Tasks;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using MySqlConnector;

namespace FleetManager.Services
{
    /// <summary>
    /// Helper pour créer des connexions de base de données compatibles avec SQLite et MySQL
    /// </summary>
    public static class DatabaseConnectionHelper
    {
        /// <summary>
        /// Crée une connexion de base de données appropriée selon le type détecté
        /// </summary>
        public static async Task<DbConnection> CreateConnectionAsync(FleetDbContext context)
        {
            var connection = context.Database.GetDbConnection();
            if (connection.State != System.Data.ConnectionState.Open)
            {
                await connection.OpenAsync();
            }
            return connection;
        }

        /// <summary>
        /// Crée une commande de base de données appropriée
        /// </summary>
        public static DbCommand CreateCommand(string sql, DbConnection connection)
        {
            return connection.CreateCommand();
        }

        /// <summary>
        /// Adapte une requête SQL pour SQLite si nécessaire
        /// </summary>
        public static string AdaptSqlForDatabase(string sql, FleetDbContext context)
        {
            var connection = context.Database.GetDbConnection();
            
            // Si c'est SQLite, adapter certaines syntaxes MySQL
            if (connection is SqliteConnection)
            {
                // LAST_INSERT_ID() devient last_insert_rowid() pour SQLite
                sql = sql.Replace("LAST_INSERT_ID()", "last_insert_rowid()");
                // AUTO_INCREMENT devient AUTOINCREMENT (mais généralement géré par EF Core)
                sql = sql.Replace("AUTO_INCREMENT", "AUTOINCREMENT");
            }
            
            return sql;
        }

        /// <summary>
        /// Obtient l'ID de la dernière insertion (compatible SQLite et MySQL)
        /// </summary>
        public static async Task<int> GetLastInsertIdAsync(DbConnection connection, FleetDbContext context)
        {
            var command = connection.CreateCommand();
            
            if (connection is SqliteConnection)
            {
                command.CommandText = "SELECT last_insert_rowid();";
            }
            else if (connection is MySqlConnection)
            {
                command.CommandText = "SELECT LAST_INSERT_ID();";
            }
            else
            {
                throw new NotSupportedException($"Type de connexion non supporté: {connection.GetType().Name}");
            }
            
            var result = await command.ExecuteScalarAsync();
            return Convert.ToInt32(result);
        }
    }
}

