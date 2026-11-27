using Lumina.Data.Files;

namespace GPoseStudio;

internal sealed class TalkBoxGameFiles : TalkBox.IGameFiles
{
    public byte[]? File(string path)
    {
        try { return Services.Data.GetFile(path)?.Data; }
        catch { return null; }
    }

    public (int W, int H, byte[] Bgra)? Texture(string path)
    {
        try
        {
            var t = Services.Data.GetFile<TexFile>(path);
            if (t == null) return null;
            return (t.Header.Width, t.Header.Height, t.ImageData);
        }
        catch { return null; }
    }
}
