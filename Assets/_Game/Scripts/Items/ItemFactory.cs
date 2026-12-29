using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public static class ItemFactory
    {
        static int nextId;

        public static WorldItem Spawn(string itemId, Vector3 position)
        {
            nextId++;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "Item_" + itemId + "_" + nextId;
            go.transform.position = position;
            go.transform.localScale = new Vector3(0.25f, 0.25f, 0.25f);
            var renderer = go.GetComponent<Renderer>();
            renderer.material.color = WorldItem.ColorFor(itemId);
            var body = go.AddComponent<Rigidbody>();
            body.mass = 0.4f;
            var item = go.AddComponent<WorldItem>();
            item.itemId = itemId;
            CheckoutAtDawn.Art.HotelArt.DressItem(go, itemId);
            ItemWorldLimit.Register(item);
            return item;
        }
    }
}
