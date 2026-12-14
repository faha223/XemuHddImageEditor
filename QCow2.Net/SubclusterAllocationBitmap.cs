namespace QCow2.Net
{
    public class SubclusterAllocationBitmap(ulong bits)
    {
        /// <summary>
        /// Bits 0-31: Allocation status (one bit per subcluster)
        ///           1: the subcluster is allocated. In this case the
        ///              host cluster offset field must contain a valid
        ///              offset.
        ///           0: the subcluster is not allocated. In this case
        ///              read requests shall go to the backing file or
        ///              return zeros if there is no backing file data.
        ///
        /// Bits are assigned starting from the least significant
        /// one (i.e. bit x is used for subcluster x).
        /// </summary>
        private ulong _bits = bits;

        public bool IsSubclusterAllocated(int subclusterIndex)
        {
            if(subclusterIndex < 0 || subclusterIndex > 31)
                throw new ArgumentOutOfRangeException(nameof(subclusterIndex), "Subcluster index must be between 0 and 31 inclusive.");

            return (_bits & (1UL << subclusterIndex)) != 0;
        }

        public bool SubclusterReadsAsZeroes(int subclusterIndex)
        {
            if(subclusterIndex < 0 || subclusterIndex > 31)
                throw new ArgumentOutOfRangeException(nameof(subclusterIndex), "Subcluster index must be between 0 and 31 inclusive.");

            return (_bits & (1UL << (subclusterIndex + 32))) != 0;
        }

        public void Print()
        {
            Console.WriteLine($"Subcluster Allocation Bitmap: {_bits:X8}");
            for(int i = 0; i < 32; i++)
            {
                Console.WriteLine($"   Subcluster {i}: {(IsSubclusterAllocated(i) ? "Allocated" : "Unallocated")}");
            }
        }
    }
}