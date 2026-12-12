using System.Collections.Generic;
using System.Text;

namespace Tide.Core
{
    /// <summary>Writes a LevelDef in the level file format (the same one LevelLoader reads). Engine-free.</summary>
    public static class LevelJson
    {
        public static string Write(LevelDef l)
        {
            var sb = new StringBuilder();
            sb.Append("{\n");
            sb.Append($"  \"id\": {l.Id}, \"region\": {l.Region}, \"difficulty\": {l.Difficulty},\n");
            sb.Append($"  \"w\": {l.W}, \"h\": {l.H}, \"moves\": {l.Moves}, \"colors\": {l.Colors}, \"seed\": {l.Seed},\n");
            if (l.Mask != null)
            {
                sb.Append("  \"mask\": [\n");
                for (int i = 0; i < l.Mask.Length; i++)
                    sb.Append("    \"").Append(l.Mask[i]).Append(i < l.Mask.Length - 1 ? "\",\n" : "\"\n");
                sb.Append("  ],\n");
            }
            sb.Append("  \"cells\": [");
            for (int i = 0; i < l.Cells.Count; i++)
            {
                var c = l.Cells[i];
                var layers = new List<string>();
                foreach (var x in c.Layers) layers.Add("\"" + x + "\"");
                sb.Append(i == 0 ? "\n" : ",\n").Append($"    {{\"x\": {c.X}, \"y\": {c.Y}, \"layers\": [{string.Join(", ", layers)}]}}");
            }
            sb.Append(l.Cells.Count > 0 ? "\n  ],\n" : "],\n");
            if (l.Treasures.Count > 0)
            {
                sb.Append("  \"treasures\": [");
                for (int i = 0; i < l.Treasures.Count; i++)
                {
                    var t = l.Treasures[i];
                    sb.Append(i == 0 ? "\n" : ",\n").Append($"    {{\"kind\": \"{t.Kind}\", \"x\": {t.X}, \"y\": {t.Y}, \"w\": {t.W}, \"h\": {t.H}}}");
                }
                sb.Append("\n  ],\n");
            }
            if (l.Liquid != null)
                sb.Append($"  \"liquid\": {{ \"start\": {l.Liquid.Start}, \"risePerSource\": {l.Liquid.RisePerSource}, \"target\": {l.Liquid.Target} }},\n");
            sb.Append($"  \"goal\": \"{l.Goal}\",\n");
            sb.Append($"  \"stars\": [{l.Stars[0]}, {l.Stars[1]}, {l.Stars[2]}]\n");
            sb.Append("}\n");
            return sb.ToString();
        }
    }
}
