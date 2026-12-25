using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace APP_Shop_furniture
{
    
    public enum Role
    {
        User,
        Admin,
        SuperUser
    }

    public class User
    {
        public string Login { get; set; } = "";
        public string Password { get; set; } = "";
        public Role Role { get; set; }
        public bool IsBlocked { get; set; }
        public int FailCount { get; set; }

        public string RoleName => Role switch
        {
            Role.SuperUser => "Разработчик",
            Role.Admin => "Администратор",
            _ => "Пользователь"
        };

        public string StatusName => IsBlocked ? "Заблокирован" : "Активен";
    }
}