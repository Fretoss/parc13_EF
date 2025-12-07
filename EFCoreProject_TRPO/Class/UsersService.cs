using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Collections.ObjectModel;
using Microsoft.EntityFrameworkCore;
using System.Threading.Tasks;

namespace EFCoreProject_TRPO.Class
{
    public class UsersService
    {
        private readonly AppDbContext _db = BaseDbService.Instance.Context;

        public ObservableCollection<User> Users { get; set; } = new();

        public UsersService()
        {
            GetAll();
        }

        public bool IsLoginUnique(string login, int? currentUserId = null)
        {
            return !_db.Users.Any(u =>
                u.Login.ToLower() == login.ToLower() &&
                u.Id != (currentUserId ?? -1));
        }

        public bool IsEmailUnique(string email, int? currentUserId = null)
        {
            return !_db.Users.Any(u =>
                u.Email.ToLower() == email.ToLower() &&
                u.Id != (currentUserId ?? -1));
        }

        public void Add(User user)
        {
            var _user = new User
            {
                Login = user.Login,
                Name = user.Name,
                Email = user.Email,
                Password = user.Password,
                CreatedAt = user.CreatedAt,
                RoleId = user.RoleId,
                Profile = user.Profile ?? new UserProfile()
            };

            if (_user.Profile != null && _user.Profile.AvatarUrl == null && _user.Profile.Bio == null && _user.Profile.Phone == null)
            {
                _user.Profile.AvatarUrl = "";
                _user.Profile.Bio = "";
                _user.Profile.Phone = "";
            }

            _db.Add(_user);
            Commit();

            _db.Entry(_user).Reference(u => u.Role).Load();
            _db.Entry(_user).Reference(u => u.Profile).Load();

            Users.Add(_user);
        }

        public int Commit() => _db.SaveChanges();

        public void GetAll()
        {
            var users = _db.Users
                .Include(u => u.Role)
                .Include(u => u.Profile)
                .ToList();

            Users.Clear();
            foreach (var user in users)
            {
                if (user.Profile == null)
                {
                    user.Profile = new UserProfile();
                }
                Users.Add(user);
            }
        }

        public void Remove(User user)
        {
            // ВАЖНО: Загружаем пользователя с профилем из базы данных
            var userFromDb = _db.Users
                .Include(u => u.Profile)
                .FirstOrDefault(u => u.Id == user.Id);

            if (userFromDb == null) return;

            // Если есть профиль - удаляем его
            if (userFromDb.Profile != null)
            {
                _db.UserProfiles.Remove(userFromDb.Profile);
            }

            // Удаляем пользователя
            _db.Users.Remove(userFromDb);

            // Сохраняем изменения
            if (Commit() > 0)
            {
                // Удаляем из локальной коллекции
                var userToRemove = Users.FirstOrDefault(u => u.Id == user.Id);
                if (userToRemove != null)
                {
                    Users.Remove(userToRemove);
                }
            }
        }

        public void Update(User user)
        {
            // Обновляем пользователя в базе данных
            var existingUser = _db.Users
                .Include(u => u.Profile)
                .FirstOrDefault(u => u.Id == user.Id);

            if (existingUser != null)
            {
                // Обновляем основные свойства
                existingUser.Login = user.Login;
                existingUser.Name = user.Name;
                existingUser.Email = user.Email;
                existingUser.Password = user.Password;
                existingUser.RoleId = user.RoleId;

                // Обновляем профиль если он существует
                if (existingUser.Profile != null && user.Profile != null)
                {
                    existingUser.Profile.AvatarUrl = user.Profile.AvatarUrl;
                    existingUser.Profile.Bio = user.Profile.Bio;
                    existingUser.Profile.Phone = user.Profile.Phone;
                }
                else if (user.Profile != null)
                {
                    // Если профиля не было, создаем новый
                    existingUser.Profile = new UserProfile
                    {
                        AvatarUrl = user.Profile.AvatarUrl,
                        Bio = user.Profile.Bio,
                        Phone = user.Profile.Phone
                    };
                }

                Commit();

                // Обновляем в локальной коллекции
                var index = Users.IndexOf(Users.FirstOrDefault(u => u.Id == user.Id));
                if (index >= 0)
                {
                    _db.Entry(existingUser).Reference(u => u.Role).Load();
                    Users[index] = existingUser;
                }
            }
        }
    }
}