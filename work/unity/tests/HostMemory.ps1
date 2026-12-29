# Query the same Windows counters as FieldBody before and during texture
# verification. A sample can miss transient pressure between two uploads.
if(!('Gladiators.HostMemory' -as [type])){
    Add-Type -TypeDefinition @"
using System;
using System.Runtime.InteropServices;
namespace Gladiators {
    [StructLayout(LayoutKind.Sequential)]
    public struct HostMemory {
        public uint Length,Load;
        public ulong Physical,AvailablePhysical,Commit,AvailableCommit,Virtual,AvailableVirtual,Extended;
        [DllImport("kernel32.dll", SetLastError=true)]
        static extern bool GlobalMemoryStatusEx(ref HostMemory data);
        public static HostMemory Read(){
            var data=new HostMemory {Length=(uint)Marshal.SizeOf(typeof(HostMemory))};
            if(!GlobalMemoryStatusEx(ref data))throw new System.ComponentModel.Win32Exception(Marshal.GetLastWin32Error());
            return data;
        }
    }
}
"@
}
