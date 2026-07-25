namespace LawnEmpire.Gameplay.Lawn
{
    public interface ILawnCutSystem
    {
        int WidthCells { get; }
        int LengthCells { get; }
        int TotalCells { get; }
        int CutCells { get; }
        float Progress { get; }

        bool IsCut(int x, int z);
        bool TryCutCell(int x, int z);
        int CutRectangle(int minX, int minZ, int maxX, int maxZ);
        bool IsComplete(float threshold);
        void Reset();
    }
}
