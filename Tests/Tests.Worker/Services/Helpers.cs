using System.Runtime.InteropServices;


namespace Tests.Worker.Services;


internal static class Helpers
{
    // Keep these layouts aligned with the internal Fakedll.DbCar and Fakedll.DbUser structures.
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Ansi)]
    internal struct NativeCar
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
    internal struct NativeUser
    {
        public int UserId;


        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string Username;


        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)]
        public string Email;
    }
}

