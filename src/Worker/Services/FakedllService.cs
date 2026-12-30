using BachelorProduct.Contracts.Models;
using BachelorProduct.Worker.Natives;
using System.Runtime.InteropServices;

namespace BachelorProduct.Worker.Services
{
    public interface IFakedllService
    {
        Task<IReadOnlyList<CarModel>> GetAllCars();
        Task<IReadOnlyList<UserModel>> GetAllUsers();
        bool Login(string username, string password, out int userId, out string email, out string role);
    }

    public sealed class FakedllService : IFakedllService
    {
        private readonly IFakedllNative _fakedllNative;
        public FakedllService(IFakedllNative fakedllNative)
        {
            _fakedllNative = fakedllNative;
        }
        public async Task<IReadOnlyList<CarModel>> GetAllCars()
        {
            IntPtr data = _fakedllNative.GetDataFromDb();
            if(data == IntPtr.Zero)
            {
                throw new InvalidOperationException("GetDataFromDb returned  a null pointer.");
            }

            // Number of cars
            int count = _fakedllNative.GetDataCount();
            // How many bytes one igem occupies
            int itemSize = Marshal.SizeOf<Fakedll.DbCar>();
            var cars = new List<CarModel>(count);

            for (int i = 0; i < count; i++)
            {
                IntPtr itemAddress = IntPtr.Add(data, i * itemSize);
                Fakedll.DbCar item = Marshal.PtrToStructure<Fakedll.DbCar>(itemAddress);
                cars.Add(new CarModel
                {
                    Id = item.Id,
                    Manufacturer = item.Manufacturer,
                    Name = item.Name,
                    Price = item.Price,
                    Year = item.Year
                });
            }
            return cars;
        }

        public Task<IReadOnlyList<UserModel>> GetAllUsers()
        {
            IntPtr data = _fakedllNative.GetUsers();
            if (data == IntPtr.Zero)
            {
                throw new InvalidOperationException("GetUsers returned a null pointer.");
            }


            const int userCount = 3;
            int itemSize = Marshal.SizeOf<Fakedll.DbUser>();
            var users = new List<UserModel>(userCount);


            for (int i = 0; i < userCount; i++)
            {
                IntPtr itemAddress = IntPtr.Add(data, i * itemSize);
                Fakedll.DbUser item = Marshal.PtrToStructure<Fakedll.DbUser>(itemAddress);
                users.Add(new UserModel
                {
                    Id = item.UserId,
                    Username = item.Username,
                    Email = item.Email
                });
            }


            return Task.FromResult<IReadOnlyList<UserModel>>(users);
        }

        public bool Login(string username, string password, out int userId, out string email, out string role)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(username);
            ArgumentException.ThrowIfNullOrEmpty(password);

            if (username.Contains('\0'))
            {
                throw new ArgumentException("Username must not contain null characters.", nameof(username));
            }

            if (password.Contains('\0'))
            {
                throw new ArgumentException("Password must not contain null characters.", nameof(password));
            }

            bool authenticated = _fakedllNative.Login(username, password, out userId, out IntPtr emailPointer, out IntPtr rolePointer);
            email = emailPointer == IntPtr.Zero
                ? string.Empty
                : Marshal.PtrToStringAnsi(emailPointer) ?? string.Empty;
            role = rolePointer == IntPtr.Zero
                ? string.Empty
                : Marshal.PtrToStringAnsi(rolePointer) ?? string.Empty;
            return authenticated;
        }
    }
}
