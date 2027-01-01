namespace GymManagement.Core.Privacy;

/// <summary>
/// Removes EXIF/text metadata from JPEG and PNG progress photos.
/// GIF and WebP are stored after signature checks; their metadata blocks are left intact
/// because a safe rewrite needs a full decoder.
/// </summary>
public static class ImageMetadataStripper
{
    public static byte[] Strip(byte[] content)
    {
        if (content.Length >= 3 && content[0] == 0xFF && content[1] == 0xD8 && content[2] == 0xFF)
            return StripJpeg(content);
        if (content.Length >= 8 && content[0] == 0x89 && content[1] == 0x50 && content[2] == 0x4E && content[3] == 0x47)
            return StripPng(content);
        return content;
    }

    private static byte[] StripJpeg(byte[] content)
    {
        using var output = new MemoryStream(content.Length);
        output.WriteByte(0xFF);
        output.WriteByte(0xD8);
        var i = 2;
        while (i < content.Length)
        {
            if (content[i] != 0xFF)
            {
                output.Write(content, i, content.Length - i);
                break;
            }

            while (i < content.Length && content[i] == 0xFF)
                i++;
            if (i >= content.Length)
                break;

            var marker = content[i++];
            if (marker == 0xD9)
            {
                output.WriteByte(0xFF);
                output.WriteByte(0xD9);
                break;
            }

            if (marker == 0xDA)
            {
                output.WriteByte(0xFF);
                output.WriteByte(0xDA);
                if (i + 1 < content.Length)
                {
                    var segmentLength = (content[i] << 8) | content[i + 1];
                    output.Write(content, i, Math.Min(segmentLength, content.Length - i));
                    i += segmentLength;
                }
                if (i < content.Length)
                    output.Write(content, i, content.Length - i);
                break;
            }

            if (marker == 0x01 || (marker >= 0xD0 && marker <= 0xD7))
            {
                output.WriteByte(0xFF);
                output.WriteByte(marker);
                continue;
            }

            if (i + 1 >= content.Length)
                break;
            var length = (content[i] << 8) | content[i + 1];
            if (length < 2 || i + length > content.Length)
            {
                output.Write(content, i - 2, content.Length - (i - 2));
                break;
            }

            var drop = marker is 0xE1 or 0xED or 0xFE; // APP1 EXIF/XMP, APP13 IPTC, COM
            if (!drop)
            {
                output.WriteByte(0xFF);
                output.WriteByte(marker);
                output.Write(content, i, length);
            }
            i += length;
        }

        return output.ToArray();
    }

    private static byte[] StripPng(byte[] content)
    {
        using var output = new MemoryStream(content.Length);
        output.Write(content, 0, 8);
        var i = 8;
        while (i + 12 <= content.Length)
        {
            var length = (content[i] << 24) | (content[i + 1] << 16) | (content[i + 2] << 8) | content[i + 3];
            if (length < 0 || i + 12 + length > content.Length)
                break;
            var type = System.Text.Encoding.ASCII.GetString(content, i + 4, 4);
            var drop = type is "eXIf" or "tEXt" or "zTXt" or "iTXt" or "tIME";
            if (!drop)
                output.Write(content, i, 12 + length);
            i += 12 + length;
            if (type == "IEND")
                break;
        }
        return output.ToArray();
    }
}
