namespace QCow2.Net
{
    public static class Constants
    {
        public const int QCOW_MAGIC = 0x514649fb;   // "QFI\xfb"

        // Cluster constraints
        public const int MinClusterBits = 9; // 512 bytes minimum
        public const int MaxClusterBits = 21; // 2 MB maximum
        public const int DefaultClusterSize = 65536; // 64 KB default

        // Size limits (qemu implementation)
        public const int QCowMaxL1Size = (32 * 1024 * 1024); // 32 MB
        public const int QCowMaxReftableSize = 8 * 1024 * 1024; // 8 MB
        public const int QCowMaxSnapshots = 65536;
        public const ulong QCowMaxClusterOffset = ((1UL << 56) - 1); // ~64 PB

        // Entry Sizes
        public const int L1TableEntrySize = 8;              // 8 bytes per L1 Entry
        public const int L2TableEntrySize_Normal = 8;       // 8 bytes per normal L2 Entry
        public const int L2TableEntrySize_Extended = 16;    // 16 bytes per extended L2 Entry
        public const int RefcountTableEntrySize = 8;        // 8 bytes per Refcount Table Entry

        public const int QCow2CompressedSectorSize = 512;

        public const ulong QCow2_Flag_Copied = (1UL << 63);     // Refcount == 1
        public const ulong QCow2_Flag_Compressed = (1UL << 62); // Cluster is compressed
        public const ulong QCow2_Flag_Zero = (1UL << 0);        // Reads as Zeros (v3+)

        public const ulong Bits0Through61 = 0x3FFFFFFFFFFFFFFF; // Mask to extract bits 0-61 from a 64-bit value    

        public const ulong Bits9Through55 = 0x007FFFFFFFFFFE00; // Mask to extract bits 9-55 from a 64-bit value

        public const ulong Bits9Through63 = 0xFFFFFFFFFFFFFE00; // Mask to extract bits 9-63 from a 64-bit value
    }
}