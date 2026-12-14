using System.Runtime.InteropServices;
using InteropHelpers;
using QCow2.Net.Enums;
using QCow2.Net.Structures;

namespace QCow2.Net
{
    public class QCow2Image
    {
        public ImageHeaderV3 ImageHeader {get; private set;}
        public List<HeaderExtensionRequiredData> headerExtensions { get; private set; } = [];

        public RefcountTable refcountTable;
        public L1Table l1Table;

        private Stream _source;

        private Stream _allZeroesStream => new MemoryStream(new byte[1 << (int)ImageHeader.ClusterBits]);

        public bool UsesExtendedL2Entries => ImageHeader.IncompatibleFeatures.HasFlag(IncompatibleFeatures.ExtendedL2Entries);

        public QCow2Image(string filename): this(new FileStream(filename, FileMode.Open))
        {
        }

        public QCow2Image(Stream source)
        {
            _source = source;
            Load();

            // Read the RefcountTable and L1Table
            refcountTable = RefcountTable.Read(_source, ImageHeader);
            //refcountTable.Print();

            l1Table = L1Table.Read(_source, ImageHeader);
            l1Table.Print();
        }

        private void Load()
        {
            ImageHeader = _source.Read<ImageHeaderV3>(true);
            PrintFileHeader(ImageHeader);
            if(ImageHeader.IncompatibleFeatures.HasFlag(IncompatibleFeatures.Compression))
            {
                Console.WriteLine("File has Compression feature enabled.");
            }
            if(ImageHeader.HeaderLength > 104)
            {
                Console.WriteLine("File has optional bit field and padding");
                byte optionalBits = (byte)_source.ReadByte();
                Console.WriteLine($"Optional Bits: {optionalBits:B8}");

                // Consume the padding bytes until we reach the end of the header
                while(_source.Position < ImageHeader.HeaderLength)
                    _ = _source.ReadByte();
            }

            Console.WriteLine("--- Start of Header Extensions ---");
            var headerExtension = _source.Read<HeaderExtensionRequiredData>(true);
            while(headerExtension.Type != HeaderExtensionType.EndOfHeaderExtensionArea && headerExtension.Length > 0)
            {
                Console.WriteLine($"Header Extension Type: {headerExtension.Type}");
                
                if(headerExtension.Type == HeaderExtensionType.FeatureNameTable)
                {
                    // Read each entry
                    var numEntries = headerExtension.Length / 48;
                    Console.WriteLine($"Number of Features: {numEntries}");
                    for(uint i = 0; i < numEntries; i++)
                    {
                        Console.WriteLine("Feature:");
                        var featureName = _source.Read<FeatureNameTableEntry>(true);
                        PrintFeatureName(featureName);
                    }
                }
                else if(headerExtension.Type == HeaderExtensionType.BitmapsExtension)
                {
                    Console.WriteLine("---UNTESTED----");
                    var bmpExt = _source.Read<BitmapsExtension>(true);
                    PrintBitmapExtension(bmpExt);
                }
                else
                {
                    Console.WriteLine("Unexpected Extension Type. Ignoring.");
                    Console.WriteLine($"Header Extension Length: {headerExtension.Length}");
                    _source.Seek(headerExtension.Length, SeekOrigin.Current);
                }

                // Read Next Header
                headerExtension = _source.Read<HeaderExtensionRequiredData>(true);
            }

            Console.WriteLine("--- End of Header Extensions ---");
        }

        public bool IsClusterCompressed(long offset)
        {
            long cluster_size = 1U << (int)ImageHeader.ClusterBits;
            long l2_entries = UsesExtendedL2Entries ? 
                cluster_size / (2 * sizeof(ulong)) : 
                cluster_size / sizeof(ulong);
            long l2_bits = (long)Math.Log2(l2_entries);                // e.g., 13

            // Address translation
            long l1_index = offset >> (int)(l2_bits + ImageHeader.ClusterBits);
            long l2_index = (offset >> (int)ImageHeader.ClusterBits) & (l2_entries - 1);

            L2Table l2_table = new L2Table(_source, l1Table.GetEntry(l1_index).ImageOffset, ImageHeader);
            return l2_table.GetEntry(l2_index / Marshal.SizeOf<ulong>()).IsCompressed;
        }

        public Stream GetClusterStream(long offset)
        {
            long cluster_size = 1U << (int)ImageHeader.ClusterBits;
            long l2_entries = UsesExtendedL2Entries ? 
                cluster_size / (2 * sizeof(ulong)) : 
                cluster_size / sizeof(ulong);
            long l2_bits = (long)Math.Log2(l2_entries);                // e.g., 13

            // Address translation
            long l1_index = offset >> (int)(l2_bits + ImageHeader.ClusterBits);
            long l2_index = (offset >> (int)ImageHeader.ClusterBits) & (l2_entries - 1);

            L2Table l2_table = new L2Table(_source, l1Table.GetEntry(l1_index).ImageOffset, ImageHeader);
            var entry = l2_table.GetEntry(l2_index);
            if(entry.IsUnallocated)
                return _allZeroesStream;
            if(entry.IsCompressed)
            {
                System.Diagnostics.Debug.WriteLine("Compressed cluster encountered at offset: " + offset);
                return _allZeroesStream; // TODO: Implement compressed cluster reading. 
                // For now, just return zeroes for compressed clusters since we don't 
                // have any of those in our test files (that I've found so far)and it 
                // will allow us to test the rest of the code.
            }
            else if(entry.Status)
                return _allZeroesStream;

            var clusterDescriptor = entry.StandardClusterDescriptor;
            if(clusterDescriptor.ReadsAsZero)
                return _allZeroesStream;
            var clusterStream = new Substream(_source, clusterDescriptor.HostClusterOffset, cluster_size);
            clusterStream.Seek(offset % cluster_size, SeekOrigin.Begin);
            return clusterStream;
        }

        private static void PrintFileHeader(ImageHeaderV3 imageHeader)
        {
            Console.WriteLine($"Magic: \"{(char)(imageHeader.Magic >> 24)}{(char)((imageHeader.Magic & 0xff0000) >> 16)}{(char)((imageHeader.Magic & 0xff00) >> 8)}\\x{(imageHeader.Magic & 0xff):x}\"");
            Console.WriteLine($"Version: {imageHeader.Version}");
            Console.WriteLine($"BackingFileOffset: {imageHeader.BackingFileOffset}");
            Console.WriteLine($"BackingFileSize: {imageHeader.BackingFileSize}");
            Console.WriteLine($"ClusterBits: {imageHeader.ClusterBits}");
            Console.WriteLine($"ClusterSize: {(long)Math.Pow(2, imageHeader.ClusterBits)}");
            Console.WriteLine($"Size: {imageHeader.Size}");
            Console.WriteLine($"CryptMethod: {imageHeader.CryptMethod}");
            Console.WriteLine($"L1Size: {imageHeader.L1Size}");
            Console.WriteLine($"L1TableOffset: {imageHeader.L1TableOffset}");
            Console.WriteLine($"RefcountTableOffset: {imageHeader.RefcountTableOffset}");
            Console.WriteLine($"RefcountTableClusters: {imageHeader.RefcountTableClusters}");
            Console.WriteLine($"NumberOfSnapshots: {imageHeader.NumberOfSnapshots}");
            Console.WriteLine($"SnapshotsOffsets: {imageHeader.SnapshotsOffsets}");

            Console.WriteLine("--- The next values are expected to be 0 unless Version = 3+ ---");

            Console.WriteLine($"IncompatibleFeatures: {imageHeader.IncompatibleFeatures} ({(ulong)imageHeader.IncompatibleFeatures:X16})");
            Console.WriteLine($"CompatibleFeatures: {imageHeader.CompatibleFeatures}");
            Console.WriteLine($"AutoclearFeatures: {imageHeader.AutoclearFeatures}");
            Console.WriteLine($"RefcountOrder: {imageHeader.RefcountOrder}");
            Console.WriteLine($"RefcountBits: {1UL << (int)imageHeader.RefcountOrder}");
            Console.WriteLine($"HeaderLength: {imageHeader.HeaderLength}");
        }

        private static void PrintFeatureName(FeatureNameTableEntry featureName)
        {
            Console.WriteLine($"\tType: {featureName.Type}");
            Console.WriteLine($"\tBit Number: {featureName.BitNumber}");
            Console.WriteLine($"\tName: {featureName.Name}");
        }

        private static void PrintBitmapExtension(BitmapsExtension bmpExt)
        {
            Console.WriteLine($"Number of Bitmaps: {bmpExt.NumberOfBitmaps}");
            Console.WriteLine($"Reserved (0): {bmpExt.Reserved}");
            Console.WriteLine($"Bitmap Directory Size: {bmpExt.BitmapDirectorySize}");
            Console.WriteLine($"Bitmap Directory Offset: {bmpExt.BitmapDirectoryOffset}");
        }
    }
}