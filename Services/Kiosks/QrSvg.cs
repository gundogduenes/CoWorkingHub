using QRCoder;

namespace CoWorkingHub.Services.Kiosks;

public static class QrSvg
{
    public static string Create(string text)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(text, QRCodeGenerator.ECCLevel.M);
        return new SvgQRCode(data).GetGraphic(8);
    }
}
