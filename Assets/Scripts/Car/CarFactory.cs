using UnityEngine;

namespace USR
{
    /// <summary>Merakit GameObject mobil lengkap (Rigidbody, WheelCollider, efek, audio).</summary>
    public static class CarFactory
    {
        public static CarController Create(CarDefinition def, int[] upgrades, int colorIndex, Vector3 position,
            Quaternion rotation, bool isPlayer)
        {
            GameObject go = new GameObject((isPlayer ? "Player_" : "AI_") + def.id);
            go.transform.SetPositionAndRotation(position, rotation);
            Rigidbody body = go.AddComponent<Rigidbody>();
            body.position = position;

            Color color = CarCatalog.Paints[Mathf.Abs(colorIndex) % CarCatalog.Paints.Length];
            CarVisual visual = CarVisualBuilder.Build(def, color, go.transform);

            CarController car = go.AddComponent<CarController>();
            car.Initialize(def, UpgradeSystem.Compute(def, upgrades), visual);
            go.AddComponent<CarEffects>().Initialize(car);
            go.AddComponent<CarAudio>().Initialize(car, isPlayer);
            return car;
        }
    }
}
