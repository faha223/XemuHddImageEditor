using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using QCow2.Net.Structures;
using Xunit;

namespace QCow2.Net.UnitTests;

public class QCow2Tests
{
    private static readonly string hddImageDirectory = "/Users/fred/Xemu/HDD";
    private const string qcow2ImageFileName = "xbox_hdd_backup.qcow2";
    private const string rawImageFileName = "xbox_hdd_backup.img";

    private static readonly string qcow2FilePath = Path.Combine(hddImageDirectory, qcow2ImageFileName);
    private static readonly string rawFilePath = Path.Combine(hddImageDirectory, rawImageFileName);

    private const int bufferSize = 4 * 1024 * 1024; // 4 MiB

    static QCow2Tests()
    {
        Console.WriteLine("This system is little-endian: " + BitConverter.IsLittleEndian);
        ulong bits9Through55 = 0;
        for(int i = 9; i <= 55; i++)
            bits9Through55 |= 1UL << i;

        Console.WriteLine("Bits 9 through 55 mask: " + Constants.Bits9Through55.ToString("X"));
    }

    private static void ConvertQCow2ToRaw(string qcow2FilePath, string rawFilePath)
    {
        if(File.Exists(rawFilePath))
            File.Delete(rawFilePath);

        Process.Start(new ProcessStartInfo
        {
            FileName = "qemu-img",
            Arguments = string.Join(" ", [
                "convert",                  // Convert command
                "-f", "qcow2",              // From QCow2
                "-O", "raw",                // To Raw
                $"\"{qcow2FilePath}\"",     // Input file
                $"\"{rawFilePath}\""        // Output file
            ])
        })?.WaitForExit();
    }

    [Fact]
    public void TestQCow2HeaderSize()
    {
        const int headerSize = 104;
        int actualHeaderSize = Marshal.SizeOf<ImageHeaderV3>();
        Assert.Equal(headerSize, actualHeaderSize);
    }

    [Fact]
    public void TestConvertQCow2ToRaw()
    {
        var buffer = new byte[bufferSize];

        // Convert the QCow2 file to a raw file using qemu-img convert, to ensure that there's nothing wrong with the Raw image file itself
        ConvertQCow2ToRaw(qcow2FilePath, rawFilePath);

        var fileStream = new FileStream(qcow2FilePath, FileMode.Open, FileAccess.Read);
        var rawFileStream = new FileStream(rawFilePath, FileMode.Open, FileAccess.Read);
        var qcow2Stream = new QCow2Stream(fileStream);

        var sha256 = SHA256.Create();

        // Compare their lengths first, if they are not the same, there is no need to compare the contents
        Assert.Equal(rawFileStream.Length, qcow2Stream.Length);

        byte[] expectedPage = new byte[4096];
        byte[] actualPage = new byte[4096];
        while(rawFileStream.Position < rawFileStream.Length)
        {
            rawFileStream.ReadExactly(expectedPage, 0, expectedPage.Length);
            qcow2Stream.ReadExactly(actualPage, 0, actualPage.Length);

            for(int i = 0; i < expectedPage.Length; i++)
            {
                byte expectedByte = expectedPage[i];
                byte actualByte = actualPage[i];
                if(expectedByte != actualByte) {
                    Assert.Fail($"The contents of the raw file and the qcow2 file do not match at position {rawFileStream.Position - expectedPage.Length + i}. " +
                    "This indicates that the conversion was not successful.");
                }
            }
        }

        var rawFileHash = sha256.ComputeHash(rawFileStream);
        var qcow2FileHash = sha256.ComputeHash(qcow2Stream);

        if(!rawFileHash.SequenceEqual(qcow2FileHash))
        {
            Assert.Fail("The contents of the raw file and the qcow2 file do not match. This indicates that the conversion was not successful.");
        }
    }
}
