using Demo.Contracts.Interfaces;
using Demo.Contracts.Models;

namespace Demo.InspectionCore.Algorithms;

/// <summary>
/// 보고서의 D2D(Die-to-Die) 알고리즘 컨셉을 아주 단순화한 버전.
/// 실제로는 회전 보정 / Tile Align / Subpixel 보정 / DisColor 정규화까지 들어가지만,
/// 이 데모는 "같은 크기의 두 이미지를 타일 단위로 잘라 평균 밝기 차이를 비교하고,
/// Sensitivity를 넘으면 결함으로 판정한다"는 핵심 아이디어만 재현한다.
/// </summary>
public static class D2DInspector
{
    public static List<DefectPoint> Compare(GrayscaleImage reference, GrayscaleImage target, int tileSize, int sensitivity)
    {
        if (reference.Width != target.Width || reference.Height != target.Height)
            throw new ArgumentException("reference/target 이미지 크기가 다릅니다.");

        var defects = new List<DefectPoint>();
        int tilesX = reference.Width / tileSize;
        int tilesY = reference.Height / tileSize;

        for (int ty = 0; ty < tilesY; ty++)
        {
            for (int tx = 0; tx < tilesX; tx++)
            {
                var diff = AverageTileDiff(reference, target, tx * tileSize, ty * tileSize, tileSize);
                if (Math.Abs(diff) >= sensitivity)
                {
                    defects.Add(new DefectPoint { TileX = tx, TileY = ty, Score = (int)Math.Round(diff) });
                }
            }
        }

        return defects;
    }

    private static double AverageTileDiff(GrayscaleImage a, GrayscaleImage b, int startX, int startY, int size)
    {
        long sum = 0;
        int count = 0;
        for (int y = startY; y < startY + size; y++)
        {
            for (int x = startX; x < startX + size; x++)
            {
                sum += b[x, y] - a[x, y];
                count++;
            }
        }
        return (double)sum / count;
    }
}
