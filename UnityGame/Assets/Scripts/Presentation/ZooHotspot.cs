using UnityEngine;

namespace ZooRummel
{
    public enum ZooPlace { Habitat, Warehouse, Entrance, Field, Production, Orders, Staff, Events, Online, Market, Guild, Credits }
    public sealed class ZooHotspot : MonoBehaviour
    {
        public ZooPlace Place;
        public int SpeciesIndex;
    }
}
