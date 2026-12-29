using System.Collections.Generic;
using UnityEngine;

namespace CheckoutAtDawn.Items
{
    public static class ItemWorldLimit
    {
        static readonly Dictionary<string, List<WorldItem>> Items = new Dictionary<string, List<WorldItem>>();

        public static void Register(WorldItem item)
        {
            List<WorldItem> list;
            if (!Items.TryGetValue(item.itemId, out list))
            {
                list = new List<WorldItem>();
                Items[item.itemId] = list;
            }

            list.Add(item);
        }

        public static void Enforce(string itemId, int maxInWorld)
        {
            List<WorldItem> list;
            if (!Items.TryGetValue(itemId, out list))
            {
                return;
            }

            list.RemoveAll(i => i == null);
            while (CountExisting(list) > maxInWorld)
            {
                WorldItem oldest = null;
                for (var i = 0; i < list.Count; i++)
                {
                    if (list[i] != null && !list[i].held)
                    {
                        oldest = list[i];
                        break;
                    }
                }

                if (oldest == null)
                {
                    break;
                }

                list.Remove(oldest);
                Object.Destroy(oldest.gameObject);
            }
        }

        static int CountExisting(List<WorldItem> list)
        {
            var count = 0;
            for (var i = 0; i < list.Count; i++)
            {
                if (list[i] != null)
                {
                    count++;
                }
            }

            return count;
        }
    }
}
