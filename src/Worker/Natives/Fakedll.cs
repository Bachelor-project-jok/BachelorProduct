using System.Runtime.InteropServices;

namespace BachelorProduct.Worker.Natives
{
    internal static class Fakedll
    {
        private const string DLL_NAME = "fakedll.dll";
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        internal struct DbCar
        {
            public int Id;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string Manufacturer;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string Name;
            public int Price;
            public int Year;
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        internal struct DbUser
        {
            public int UserId;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string Username;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
            public string Email;
        }

        [DllImport(DLL_NAME, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        internal static extern int GetDataCount();

        [DllImport(DLL_NAME, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        internal static extern IntPtr GetUsers();

        /// <summary>
        ///
        /// </summary>
        /// <returns>Inteager representing a memory address</returns>
        [DllImport(DLL_NAME, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        internal static extern IntPtr GetDataFromDb();

        [DllImport(DLL_NAME, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        internal static extern bool Login(
            [MarshalAs(UnmanagedType.LPStr)] string username,
            [MarshalAs(UnmanagedType.LPStr)] string password,
            out int userId,
            out IntPtr email);
    }
}
