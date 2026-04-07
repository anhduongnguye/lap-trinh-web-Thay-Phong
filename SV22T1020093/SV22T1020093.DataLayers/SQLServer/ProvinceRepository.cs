using Dapper;
using Microsoft.Data.SqlClient;
using SV22T1020093.DataLayers.Interfaces;
using SV22T1020093.Models.DataDictionary;
using System.Data;

namespace SV22T1020093.DataLayers.SQLServer
{
    /// <summary>
    /// Lớp thực hiện các thao tác truy xuất dữ liệu liên quan đến bảng Province
    /// trong cơ sở dữ liệu SQL Server.
    /// Cài đặt interface IDataDictionaryRepository với kiểu dữ liệu Province.
    /// </summary>
    public class ProvinceRepository : IDataDictionaryRepository<Province>
    {
        private readonly string _connectionString;

        /// <summary>
        /// Khởi tạo đối tượng ProvinceRepository với chuỗi kết nối đến cơ sở dữ liệu.
        /// </summary>
        /// <param name="connectionString">Chuỗi kết nối đến SQL Server</param>
        public ProvinceRepository(string connectionString)
        {
            _connectionString = connectionString;
        }

        /// <summary>
        /// Lấy toàn bộ danh sách tỉnh thành từ cơ sở dữ liệu.
        /// </summary>
        /// <returns>
        /// Trả về danh sách các đối tượng Province dưới dạng List.
        /// </returns>
        public async Task<List<Province>> ListAsync()
        {
            using (IDbConnection connection = new SqlConnection(_connectionString))
            {
                string sql = @"SELECT ProvinceName FROM Provinces";
                var data = await connection.QueryAsync<Province>(sql);
                return data.ToList();
            }
        }
    }
}