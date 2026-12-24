using System.Collections.Generic;
using AshLan;
using UnityEngine;

// The entire crossing stays on the terrain triangles. Water and drowned tiles
// are shaded in Relief.shader, with fine brass detailing baked here.
internal static class SanctuaryCanal
{
    static readonly Color Patina = new Color32(155,166,115,255);
    static readonly Color Glint = new Color32(226,212,152,255);

    internal static void Bake(ArenaRelief relief,string folder,Material material)
    {
        var group=SanctuaryDistricts.Group(relief.transform,"Canal");
        // Older prefabs contain raised parapets and separate staircases in
        // the former river. Both landings are now part of their court paving.
        foreach(var name in new[]{"Bridge-Loggias","Dragon-Watersteps","Guardian-Watersteps"})
        {
            var previous=group.Find(name);
            if(previous)Object.DestroyImmediate(previous.gameObject);
        }

        var ford=new SanctuaryPaving.Inlay(relief,new List<Vector2>());
        var axis=new Vector2(1,1).normalized;
        var cross=new Vector2(-axis.y,axis.x);
        ford.Sun(Vector2.zero,3.74f,submerged:true);

        // Six paired ornaments on the wet stone, aligned to the submerged
        // courses. Leave the full length of both reed beds free of masonry.
        foreach(int side in new[]{-1,1})
        {
            var offset=cross*(5.93f*side);
            for(int panel=0;panel<6;panel++)
            {
                float station=(panel-2.5f)*5.888f;
                var p=offset+axis*station;
                ford.Band(p-axis*2.64f,p+axis*2.64f,.115f,Patina);
                ford.Lozenge(p,axis,.91f,.34f,Glint,.039f);
                ford.Lozenge(p,axis,.59f,.19f,Patina,.050f);
            }
        }
        ford.Save(group,folder,"Shallow-Ford",material);
    }
}
