using System.Text.Json.Serialization;

namespace Demo.Contracts.Interfaces;

/// <summary>
/// 카메라 공통 인터페이스. 실제 환경에서는 이 자리에 Sapera SDK(Teledyne DALSA) 래퍼 구현체를 꽂는다.
/// 이 데모는 회사 Sapera 카메라 라이선스/DLL 없이 포폴/깃허브에 올릴 수 있도록
/// MockCamera(랜덤 그레이스케일 이미지 생성)만 제공한다.
///
/// 실제 Sapera 연동 시 확장 지점:
///   public class SaperaCamera : ICamera
///   {
///       // SapAcqDevice, SapBuffer, SapAcqDeviceToBuf 등을 이 안에서만 사용하고
///       // 상위 레이어(Scheduler 등)는 절대 Sapera 타입을 직접 참조하지 않는다.
///   }
/// </summary>
public interface ICamera
{
    Task ConnectAsync();
    Task<GrayscaleImage> GrabAsync();
    Task DisconnectAsync();
}

/// <summary>
/// 실제 이미지 대신 사용하는 최소한의 그레이스케일 이미지 표현.
/// System.Drawing 등 플랫폼 종속 라이브러리 없이 어떤 OS에서도 빌드/실행되도록
/// byte[] 픽셀 배열만 사용한다.
/// </summary>
public class GrayscaleImage
{
    public int Width { get; }
    public int Height { get; }
    public byte[] Pixels { get; } // row-major, length = Width * Height

    [JsonConstructor]
    public GrayscaleImage(int width, int height, byte[] pixels)
    {
        if (pixels.Length != width * height)
            throw new ArgumentException("pixels length must equal width*height");
        Width = width;
        Height = height;
        Pixels = pixels;
    }

    public byte this[int x, int y] => Pixels[y * Width + x];
}
