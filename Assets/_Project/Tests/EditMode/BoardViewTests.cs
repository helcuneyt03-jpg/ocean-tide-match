using System.Linq;
using NUnit.Framework;
using Tide.View;
using UnityEngine;

namespace Tide.Tests
{
    /// <summary>Builds the real board view in edit mode (no play mode needed) and checks what it draws.</summary>
    public class BoardViewTests
    {
        GameObject _go;

        [TearDown]
        public void TearDown()
        {
            foreach (var go in Object.FindObjectsByType<GameObject>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                if (go != null && go.transform.parent == null && go.name != "Main Camera") Object.DestroyImmediate(go);
        }

        [Test]
        public void Level2_WaterIsMaskedToPlayableCellsOnly()
        {
            _go = new GameObject("Game", typeof(GameController));
            var gc = _go.GetComponent<GameController>();
            gc.Boot(2);
            var def = LevelLoader.Load(2);
            int playable = 0;
            for (int y = 0; y < def.H; y++) for (int x = 0; x < def.W; x++) if (def.Playable(x, y)) playable++;
            var masks = Object.FindObjectsByType<SpriteMask>(FindObjectsSortMode.None);
            Assert.AreEqual(playable, masks.Length, "one mask per playable cell, none over holes");
            Assert.Less(playable, def.W * def.H, "level 2 has holes, so this test means something");
        }
    }
}
