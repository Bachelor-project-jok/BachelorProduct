using System.Runtime.InteropServices;

namespace BachelorProduct.Worker.Natives
{
    internal static class Fakedll
    {
        private const string DLL_NAME = "fakedll.dll";
        internal enum UserRole
        {
            Admin = 1,
            User = 2,
            Guest = 3
        }
        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
        internal struct DbItem
        {
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
            public string Name;
            public int Price;
            public int Id;
        }

        [DllImport(DLL_NAME, ExactSpelling = true, CallingConvention = CallingConvention.StdCall)]
        internal static extern int GetDataCount();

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
            out int userId, out UserRole role);

    }
}
