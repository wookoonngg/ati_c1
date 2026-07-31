using Demo.Contracts.Interfaces;

namespace Demo.HardwareLayer.Devices;

/// <summary>
/// Sapera 카메라 SDK 자리의 Mock 구현체.
/// 실제로는 SapAcqDevice/SapBuffer 등을 통해 프레임그래버에서 이미지를 받아오지만,
/// 이 데모는 SDK/장비 없이도 동작해야 하므로 합성 그레이스케일 이미지를 생성한다.
///
/// 배경은 균일한 그레이값 + 약간의 노이즈, 그리고 확률적으로 국소 결함 패치(더 밝거나 어두운 블록)를 심어서
/// InspectionCore의 D2D 알고리즘이 실제로 "검출할 거리"가 있도록 만든다.
/// </summary>
public class MockCamera : ICamera
{
    private readonly Random _random;
    private bool _connected;

    public MockCamera(int? seed = null)
    {
        _random = seed.HasValue ? new Random(seed.Value) : new Random();
    }

    public Task ConnectAsync()
    {
        Console.WriteLine("  [MockCamera] Connect (Sapera 실장비 연동 지점)");
        _connected = true;
        return Task.CompletedTask;
    }

    public Task<GrayscaleImage> GrabAsync()
    {
        if (!_connected) throw new InvalidOperationException("Camera not connected");

        return Task.FromResult(Generate(width: 64, height: 64, baseGray: 120, defectProbability: 0.9));
    }

    /// <summary>defectProbability 확률로 이미지 내 임의 위치에 사각 결함 패치를 심는다.</summary>
    public GrayscaleImage Generate(int width, int height, byte baseGray, double defectProbability)
    {
        var pixels = new byte[width * height];
        for (int i = 0; i < pixels.Length; i++)
        {
            var noise = _random.Next(-6, 7);
            pixels[i] = (byte)Math.Clamp(baseGray + noise, 0, 255);
        }

        if (_random.NextDouble() < defectProbability)
        {
            int patchSize = _random.Next(3, 8);
            int px = _random.Next(0, width - patchSize);
            int py = _random.Next(0, height - patchSize);
            int delta = _random.Next(2, 4) == 2 ? _random.Next(40, 90) : -_random.Next(40, 90);

            for (int y = py; y < py + patchSize; y++)
            for (int x = px; x < px + patchSize; x++)
                pixels[y * width + x] = (byte)Math.Clamp(pixels[y * width + x] + delta, 0, 255);
        }

        return new GrayscaleImage(width, height, pixels);
    }

    public Task DisconnectAsync()
    {
        Console.WriteLine("  [MockCamera] Disconnect");
        _connected = false;
        return Task.CompletedTask;
    }
}
