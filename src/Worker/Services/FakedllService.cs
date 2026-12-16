using BachelorProduct.Worker.Natives;
using System.Runtime.InteropServices;

namespace BachelorProduct.Worker.Services
{

    public interface IFakedllService
    {
        Task<IReadOnlyList<NativeItem>> GetItemsAsync();
        bool Login(string username, string password, out int userId, out UserRole role);
    }
    public enum UserRole
    {
        Admin  = 0,
        User = 1,
        Guest = 2
    }

    public sealed class FakedllService : IFakedllService
    {
        public async Task<IReadOnlyList<NativeItem>> GetItemsAsync()
        {
            IntPtr data = Fakedll.GetDataFromDb();
            if(data == IntPtr.Zero)
            {
                throw new InvalidOperationException("GetDataFromDb returned  a null pointer.");
            }
            // Number of items
            int count = Fakedll.GetDataCount();
            // How many bytes one igem occupies
            int itemSize = Marshal.SizeOf<Fakedll.DbItem>();
            var items = new List<NativeItem>(count);

            for (int i = 0; i < count; i++)
            {
                IntPtr itemAddress = IntPtr.Add(data, i * itemSize);
                Fakedll.DbItem item = Marshal.PtrToStructure<Fakedll.DbItem>(itemAddress);
                items.Add(new NativeItem(item.Name, item.Price, item.Id));
            }

            return items;
        }

        public bool Login(string username, string password, out int userId, out UserRole role)
        {
            bool authenticated = Fakedll.Login(username, password, out userId, out Fakedll.UserRole nativeRole);

            role = nativeRole switch
            {
                Fakedll.UserRole.Admin => UserRole.Admin,
                Fakedll.UserRole.User => UserRole.User,
               _  => UserRole.Guest,


            };
            return authenticated;
        }

    }


    //maybe use sealed record?:
    public class NativeItem
    {
        public NativeItem(string name, int price, int id)
        {
            Name = name;
            Price = price;
            Id = id;
        }
        public string Name { get; set; }
        public int Price { get; set; }
        public int Id { get; set; }
    }
}
