using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        Transform entranceRoot, warehouseRoot, fieldRoot, warehouseDoor, ticketBarrier;
        float warehouseReactionAt = -100, entranceReactionAt = -100;

        void AttachHotspot(Transform root, ZooPlace place, int speciesIndex = -1)
        {
            var hotspot = root.gameObject.AddComponent<ZooHotspot>(); hotspot.Place = place; hotspot.SpeciesIndex = speciesIndex;
        }

        void BuildEntranceAndWarehouse()
        {
            entranceRoot = new GameObject("Besucherkasse").transform; entranceRoot.SetParent(transform, false);
            AttachHotspot(entranceRoot, ZooPlace.Entrance);
            Shape("Kassenhaus", PrimitiveType.Cube, new Vector3(5, 1, -8), new Vector3(3, 2, 2.5f), new Color(.96f, .76f, .28f), entranceRoot);
            Shape("Kassendach", PrimitiveType.Cube, new Vector3(5, 2.2f, -8), new Vector3(3.5f, .5f, 3), new Color(.74f, .26f, .2f), entranceRoot);
            Shape("Kassenfenster", PrimitiveType.Cube, new Vector3(5, 1.15f, -9.27f), new Vector3(1.7f, .85f, .06f), new Color(.24f, .51f, .56f), entranceRoot);
            Shape("Tickettheke", PrimitiveType.Cube, new Vector3(5, .65f, -9.5f), new Vector3(2, .15f, .55f), new Color(.55f, .33f, .17f), entranceRoot);
            Shape("Eingangspfosten", PrimitiveType.Cylinder, new Vector3(-1.1f, 1, -9.8f), new Vector3(.2f, 1, .2f), Accent, entranceRoot);
            Shape("Eingangspfosten", PrimitiveType.Cylinder, new Vector3(1.1f, 1, -9.8f), new Vector3(.2f, 1, .2f), Accent, entranceRoot);
            Shape("Eingangsbogen", PrimitiveType.Cube, new Vector3(0, 2.1f, -9.8f), new Vector3(2.6f, .3f, .25f), Gold, entranceRoot);
            ticketBarrier = new GameObject("Drehkreuz").transform; ticketBarrier.SetParent(entranceRoot, false); ticketBarrier.localPosition = new Vector3(0, .8f, -9.8f);
            Shape("Sperre", PrimitiveType.Cube, Vector3.zero, new Vector3(2, .12f, .15f), Color.white, ticketBarrier);

            warehouseRoot = new GameObject("Lagerhaus").transform; warehouseRoot.SetParent(transform, false);
            warehouseRoot.localPosition = new Vector3(-8, 0, -10.3f); AttachHotspot(warehouseRoot, ZooPlace.Warehouse);
            Shape("Lagerhaus", PrimitiveType.Cube, new Vector3(0, 1.1f, 0), new Vector3(3.8f, 2.2f, 3), new Color(.73f, .49f, .28f), warehouseRoot);
            Shape("Lagerdach", PrimitiveType.Cube, new Vector3(0, 2.4f, 0), new Vector3(4.2f, .5f, 3.4f), Accent, warehouseRoot);
            warehouseDoor = new GameObject("Lagertür").transform; warehouseDoor.SetParent(warehouseRoot, false); warehouseDoor.localPosition = new Vector3(-.7f, .9f, -1.53f);
            Shape("Tür", PrimitiveType.Cube, new Vector3(.65f, 0, 0), new Vector3(1.3f, 1.8f, .1f), new Color(.34f, .23f, .12f), warehouseDoor);
            for (int i = 0; i < 3; i++)
                Shape("Futterkiste", PrimitiveType.Cube, new Vector3(2.1f + i % 2 * .7f, .35f + i / 2 * .65f, -.7f), Vector3.one * .65f, new Color(.9f, .72f, .4f), warehouseRoot);
        }

        void UpdateBuildings()
        {
            float elapsed = Time.unscaledTime - warehouseReactionAt;
            float opening = elapsed < 2 ? Mathf.Sin(Mathf.Clamp01(elapsed / 2) * Mathf.PI) : 0;
            warehouseDoor.localRotation = Quaternion.Euler(0, reducedMotion ? 0 : -75 * opening, 0);
            float turn = reducedMotion ? 0 : (float)(simulation.State.visitorProgress / simulation.Rules.visitorSeconds) * 90;
            if (!reducedMotion && Time.unscaledTime - entranceReactionAt < 1.5f) turn += (Time.unscaledTime - entranceReactionAt) * 180;
            ticketBarrier.localRotation = Quaternion.Euler(0, turn, 0);
        }
    }
}
