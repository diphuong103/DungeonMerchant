using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace FourSeasonsWorld
{
    public static class OutdoorNavigationValidation
    {
        [Serializable] sealed class Report {public bool passed;public int reachableCells;public List<string> camps=new List<string>();}
        [MenuItem("Dungeon Merchant/Validation/Validate Outdoor Routes")]
        public static void Run()
        {
            if(EditorApplication.isPlaying)throw new InvalidOperationException("Validate routes in Edit Mode");
            var controller=UnityEngine.Object.FindFirstObjectByType<OutdoorCampController>();if(controller==null)throw new InvalidOperationException("Open Gameplay");
            var d=controller.definition;const int w=200,h=200;
            var walk=new bool[w*h];var seen=new bool[w*h];var overlaps=new Collider2D[32];Physics2D.SyncTransforms();
            for(int y=0;y<h;y++)for(int x=0;x<w;x++)
            {
                Vector2 point=d.min+new Vector2(x+.5f,y+.5f);bool valid=true;
                int count=Physics2D.OverlapCircle(point,.36f,ContactFilter2D.noFilter,overlaps);
                if(count==overlaps.Length)valid=false;
                for(int i=0;i<count && valid;i++){var c=overlaps[i];if(c!=null && !c.isTrigger && !c.CompareTag("Player"))valid=false;}
                walk[y*w+x]=valid;
            }
            var player=GameObject.FindGameObjectWithTag("Player");Vector2 start=(Vector2)player.transform.position-d.min;
            int sx=Mathf.Clamp(Mathf.FloorToInt(start.x),0,w-1),sy=Mathf.Clamp(Mathf.FloorToInt(start.y),0,h-1);
            int first=sy*w+sx;
            if(!walk[first]){first=-1;for(int dy=-2;dy<=2 && first<0;dy++)for(int dx=-2;dx<=2;dx++){int x=sx+dx,y=sy+dy;if(x>=0 && y>=0 && x<w && y<h && walk[y*w+x]){first=y*w+x;break;}}}
            if(first<0)throw new InvalidOperationException("No walkable Hub start");
            var queue=new Queue<int>();queue.Enqueue(first);seen[first]=true;var report=new Report();
            int[] ox={1,-1,0,0},oy={0,0,1,-1};
            while(queue.Count>0){int index=queue.Dequeue();report.reachableCells++;int x=index%w,y=index/w;for(int i=0;i<4;i++){int nx=x+ox[i],ny=y+oy[i];if(nx<0 || ny<0 || nx>=w || ny>=h)continue;int n=ny*w+nx;if(!walk[n] || seen[n])continue;seen[n]=true;queue.Enqueue(n);}}
            report.passed=true;
            foreach(var camp in d.camps)
            {
                int count=0;for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(seen[y*w+x] && Vector2.Distance(d.min+new Vector2(x+.5f,y+.5f),camp.center)<6)count++;
                report.camps.Add(camp.id+": "+count+" reachable approach cells within 6m");if(count<4)report.passed=false;
            }
            File.WriteAllText("Artifacts/TaskCompletion/outdoor-navigation.json",JsonUtility.ToJson(report,true));
            Debug.Log("Outdoor routes: "+report.passed+"; reachable cells="+report.reachableCells);
        }
    }
}
