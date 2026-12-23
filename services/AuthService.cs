using System;
using System.Data.Entity;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using shop_pc.db;

namespace shop_pc.services
{
    public static class RoleNames
    {
        public const string Admin = "Админ";
        public const string Seller = "Продавец";
        public const string Storekeeper = "Склад";
    }

    public static class AuthService
    {
        public static Users CurrentUser { get; private set; }

        private static string CurrentRole
        {
            get { return CurrentUser?.Roles?.RoleName; }
        }

        public static bool IsAdmin
        {
            get { return CurrentRole == RoleNames.Admin; }
        }
        public static bool CanSell
        {
            get { return IsAdmin || CurrentRole == RoleNames.Seller; }
        }
        public static bool CanEditCatalog
        {
            get { return IsAdmin || CurrentRole == RoleNames.Storekeeper; }
        }

        public static string Hash(string password)
        {
            using (var sha = SHA256.Create())
            {
                byte[] bytes = sha.ComputeHash(Encoding.UTF8.GetBytes(password));
                return BitConverter.ToString(bytes).Replace("-", "");
            }
        }

        public static bool Login(string login, string password)
        {
            using (var db = new shop_pcEntities())
            {
                Users user = db.Users
                    .Include(u => u.Roles)
                    .FirstOrDefault(u => u.Login == login && u.IsActive);

                if (user == null) return false;
                if (!string.Equals(user.PasswordHash, Hash(password),
                                   StringComparison.OrdinalIgnoreCase)) return false;

                CurrentUser = user;
                return true;
            }
        }

        public static void Logout()
        {
            CurrentUser = null;
        }
    }
}