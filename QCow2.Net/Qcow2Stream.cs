using System.Diagnostics;

namespace QCow2.Net
{
    public class QCow2Stream : Stream
    {
        private Stream _stream;
        private QCow2Image _image;

        public override bool CanRead => true;

        public override bool CanSeek => true;

        public override bool CanWrite => true;

        public override long Length => (long)_image.ImageHeader.Size;

        private long _position;
        public override long Position 
        {  
            get => _position;
            set { _position = value; }
        }

        public QCow2Stream(Stream underlyingStream)
        {
            _stream = underlyingStream;
            _image = new QCow2Image(underlyingStream);
        }

        public override void Flush()
        {
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            try
            {
                ArgumentNullException.ThrowIfNull(buffer);
                if (offset < 0)
                    throw new ArgumentOutOfRangeException(nameof(offset), "Offset cannot be negative.");
                if(count < 0)
                    throw new ArgumentOutOfRangeException(nameof(count), "Count cannot be negative.");
                if(offset + count > buffer.Length)
                    throw new ArgumentException("The sum of offset and count is greater than the buffer length.");
                if(count == 0)
                    return 0;
                if(Position < 0)
                    throw new IOException("Position is before the beginning of the stream.");
                if(Position > Length)
                    throw new IOException("Position is beyond the end of the stream.");
                    
                if(Position >= Length)
                    return 0;
                    
                Debug.WriteLine($"Reading {count} bytes from position {Position}.");
                using var clusterStream = _image.GetClusterStream(Position);
                int bytesRead = clusterStream.Read(buffer, offset, count);
                Position += bytesRead;
                return bytesRead;
            }
            catch(Exception ex)
            {
                Debug.WriteLine("[QCow2Stream][Read] An error occurred while reading from QCow2Stream: {ex.Message}");
                throw;
            }
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            Position = origin switch
            {
                // new position is equal to offset, clamped to the interval [0, Size]
                SeekOrigin.Begin => Math.Clamp(offset, 0, Length),    
                // new position is equal to offset, clamped to the interval [0, Size]
                SeekOrigin.End => Math.Clamp(Length + offset, 0, Length),
                // new position is equal to the current position plus the offset, clamped to the interval [0, Size]
                SeekOrigin.Current => Math.Clamp(Position + offset, 0, Length),
                // If the origin is not recognized, throw an exception
                _ => throw new ArgumentException("Invalid SeekOrigin", nameof(origin))
            };
            return Position;
        }

        public override void SetLength(long value)
        {
            // Length cannot be changed as it is determined by the image header
            throw new NotSupportedException("Cannot set length of QCow2Stream. Length is determined by the image header.");
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            // Writing is not implemented at this time
            throw new NotImplementedException("Writing to a QCow2Stream is not supported at this time.");
        }
    }
}
