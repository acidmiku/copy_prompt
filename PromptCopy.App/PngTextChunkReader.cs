using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace PromptCopy.App;

internal static class PngTextChunkReader
{
    private static readonly byte[] PngSignature = { 137, 80, 78, 71, 13, 10, 26, 10 };

    public static IReadOnlyDictionary<string, string> ReadAllTextChunks(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        using var reader = new BinaryReader(stream);

        Span<byte> signatureBuffer = stackalloc byte[8];
        if (reader.Read(signatureBuffer) != PngSignature.Length || !signatureBuffer.SequenceEqual(PngSignature))
        {
            throw new InvalidDataException("File is not a valid PNG image.");
        }

        var chunks = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        while (reader.BaseStream.Position < reader.BaseStream.Length)
        {
            var length = ReadInt32BigEndian(reader);
            if (length < 0)
            {
                throw new InvalidDataException("Encountered a corrupted PNG chunk length.");
            }

            var chunkType = ReadChunkType(reader);
            var data = reader.ReadBytes(length);
            if (data.Length != length)
            {
                throw new InvalidDataException("Unexpected end of PNG data.");
            }

            reader.ReadBytes(4); // Skip CRC

            switch (chunkType)
            {
                case "tEXt":
                    TryAddTextChunk(chunks, data);
                    break;
                case "iTXt":
                    TryAddInternationalTextChunk(chunks, data);
                    break;
                case "zTXt":
                    TryAddCompressedTextChunk(chunks, data);
                    break;
            }

            if (chunkType == "IEND")
            {
                break;
            }
        }

        return chunks;
    }

    private static int ReadInt32BigEndian(BinaryReader reader)
    {
        Span<byte> buffer = stackalloc byte[4];
        if (reader.Read(buffer) != buffer.Length)
        {
            throw new InvalidDataException("Unexpected end of PNG stream.");
        }

        return BinaryPrimitives.ReadInt32BigEndian(buffer);
    }

    private static string ReadChunkType(BinaryReader reader)
    {
        Span<byte> buffer = stackalloc byte[4];
        if (reader.Read(buffer) != buffer.Length)
        {
            throw new InvalidDataException("Unexpected end of PNG stream.");
        }

        return Encoding.ASCII.GetString(buffer);
    }

    private static void TryAddTextChunk(IDictionary<string, string> chunks, byte[] data)
    {
        var separatorIndex = Array.IndexOf(data, (byte)0);
        if (separatorIndex <= 0)
        {
            return;
        }

        var keyword = Encoding.ASCII.GetString(data, 0, separatorIndex);
        var text = Encoding.Latin1.GetString(data, separatorIndex + 1, data.Length - separatorIndex - 1);

        chunks[keyword] = text;
    }

    private static void TryAddInternationalTextChunk(IDictionary<string, string> chunks, byte[] data)
    {
        var cursor = 0;
        var keywordEnd = Array.IndexOf(data, (byte)0, cursor);
        if (keywordEnd <= 0)
        {
            return;
        }

        var keyword = Encoding.ASCII.GetString(data, cursor, keywordEnd - cursor);
        cursor = keywordEnd + 1;
        if (cursor + 2 > data.Length)
        {
            return;
        }

        var compressionFlag = data[cursor++];
        cursor++; // compression method, always 0

        var languageEnd = Array.IndexOf(data, (byte)0, cursor);
        if (languageEnd < 0)
        {
            return;
        }

        cursor = languageEnd + 1;
        var translatedEnd = Array.IndexOf(data, (byte)0, cursor);
        if (translatedEnd < 0)
        {
            return;
        }

        cursor = translatedEnd + 1;
        if (cursor >= data.Length)
        {
            return;
        }

        var remainingLength = data.Length - cursor;
        var textBytes = new byte[remainingLength];
        Buffer.BlockCopy(data, cursor, textBytes, 0, remainingLength);

        string text;
        if (compressionFlag == 1)
        {
            text = DecompressToString(textBytes, Encoding.UTF8);
        }
        else
        {
            text = Encoding.UTF8.GetString(textBytes);
        }

        chunks[keyword] = text;
    }

    private static void TryAddCompressedTextChunk(IDictionary<string, string> chunks, byte[] data)
    {
        var separatorIndex = Array.IndexOf(data, (byte)0);
        if (separatorIndex <= 0 || separatorIndex + 2 >= data.Length)
        {
            return;
        }

        var keyword = Encoding.ASCII.GetString(data, 0, separatorIndex);
        var compressionMethod = data[separatorIndex + 1];
        if (compressionMethod != 0)
        {
            return;
        }

        var compressedLength = data.Length - separatorIndex - 2;
        var compressedBytes = new byte[compressedLength];
        Buffer.BlockCopy(data, separatorIndex + 2, compressedBytes, 0, compressedLength);

        var text = DecompressToString(compressedBytes, Encoding.Latin1);
        chunks[keyword] = text;
    }

    private static string DecompressToString(byte[] data, Encoding encoding)
    {
        using var input = new MemoryStream(data);
        using var zlib = new ZLibStream(input, CompressionMode.Decompress);
        using var output = new MemoryStream();
        zlib.CopyTo(output);
        return encoding.GetString(output.ToArray());
    }
}

