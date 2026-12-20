using BachelorProduct.Contracts.Models;
using BachelorProduct.Worker.Natives;
using System.Runtime.InteropServices;

namespace BachelorProduct.Worker.Services
{
    public interface IFakedllService
    {
        Task<IReadOnlyList<Car>> GetAllCars();
        Task<IReadOnlyList<User>> GetAllUsers();
        bool Login(string username, string password, out int userId, out string email);
    }

    public sealed class FakedllService : IFakedllService
    {
        public async Task<IReadOnlyList<Car>> GetAllCars()
        {
            IntPtr data = Fakedll.GetDataFromDb();
            if(data == IntPtr.Zero)
            {
                throw new InvalidOperationException("GetDataFromDb returned  a null pointer.");
            }

            // Number of items
            int count = Fakedll.GetDataCount();
            // How many bytes one igem occupies
            int itemSize = Marshal.SizeOf<Fakedll.DbCar>();
            var items = new List<Car>(count);

            for (int i = 0; i < count; i++)
            {
                IntPtr itemAddress = IntPtr.Add(data, i * itemSize);
                Fakedll.DbCar item = Marshal.PtrToStructure<Fakedll.DbCar>(itemAddress);
                items.Add(new Car
                {
                    Id = item.Id,
                    Manufacturer = item.Manufacturer,
                    Name = item.Name,
                    Price = item.Price,
                    Year = item.Year
                });
            }
            return items;
        }

        public Task<IReadOnlyList<User>> GetAllUsers()
        {
            IntPtr data = Fakedll.GetUsers();
            if (data == IntPtr.Zero)
            {
                throw new InvalidOperationException("GetUsers returned a null pointer.");
            }


            const int userCount = 3;
            int itemSize = Marshal.SizeOf<Fakedll.DbUser>();
            var users = new List<User>(userCount);


            for (int i = 0; i < userCount; i++)
            {
                IntPtr itemAddress = IntPtr.Add(data, i * itemSize);
                Fakedll.DbUser item = Marshal.PtrToStructure<Fakedll.DbUser>(itemAddress);
                users.Add(new User
                {
                    Id = item.UserId,
                    Username = item.Username,
                    Email = item.Email
                });
            }


            return Task.FromResult<IReadOnlyList<User>>(users);
        }

        public bool Login(string username, string password, out int userId, out string email)
        {
            bool authenticated = Fakedll.Login(username, password, out userId, out IntPtr emailPointer);
            email = emailPointer == IntPtr.Zero
                ? string.Empty
                : Marshal.PtrToStringAnsi(emailPointer) ?? string.Empty;
            return authenticated;
        }
    }
}
