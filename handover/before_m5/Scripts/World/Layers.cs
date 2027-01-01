namespace Sapuwa
{
    /// <summary>Physics layers, set up by the editor script ProjectSetup.</summary>
    public static class Layers
    {
        public const int Solid = 8;          // stops people
        public const int SolidAndCamera = 9; // stops people and the camera
        public const int People = 10;
        public const int Vehicle = 11;       // the rickshaw: stops people, not itself
        public const int SolidMask = (1 << Solid) | (1 << SolidAndCamera) | (1 << Vehicle);
        public const int VehicleMask = (1 << Solid) | (1 << SolidAndCamera);
        public const int CameraMask = 1 << SolidAndCamera;
    }
}
