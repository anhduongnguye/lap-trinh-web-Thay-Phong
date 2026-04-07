using SV22T1020093.DataLayers.Interfaces;
using SV22T1020093.DataLayers.SQLServer;
using SV22T1020093.Models.Security;

namespace SV22T1020093.BusinessLayers
{
    /// <summary>
    /// Xử lý nghiệp vụ liên quan đến tài khoản người dùng
    /// </summary>
    public static class SecurityDataService
    {
        private static readonly IUserAccountRepository accountDB;

        /// <summary>
        /// Constructor
        /// </summary>
        static SecurityDataService()
        {
            accountDB = new UserAccountRepository(Configuration.ConnectionString);
        }

        /// <summary>
        /// Kiểm tra đăng nhập
        /// </summary>
        public static async Task<UserAccount?> AuthorizeAsync(string userName, string password)
        {
            return await accountDB.AuthorizeAsync(userName, password);
        }

        /// <summary>
        /// Đổi mật khẩu (lưu dạng MD5 trong CSDL)
        /// </summary>
        public static async Task<bool> ChangePasswordAsync(string userName, string newPassword)
        {
            string hashed = PasswordHasher.HashMD5(newPassword);
            return await accountDB.ChangePasswordAsync(userName, hashed);
        }
    }
}