using System.Collections.Generic;
using UnityEngine;

namespace ZooRummel
{
    public sealed partial class ZooGame
    {
        const int NavWidth=41, NavHeight=35;
        const float NavCell=.65f;
        bool[] walkable;
        bool navigationDirty=true;
        int navigationFrom=-1;
        readonly List<Vector3> navigationPoints=new List<Vector3>();

        Vector3 NavigationPoint(int node) => new Vector3(-13+(node%NavWidth)*NavCell,0,-11+(node/NavWidth)*NavCell);

        int ClosestNavigationNode(Vector3 point)
        {
            int result=-1;float distance=float.MaxValue;point.y=0;
            for(int i=0;i<walkable.Length;i++) {
                if(!walkable[i]) continue;
                float d=(NavigationPoint(i)-point).sqrMagnitude;
                if(d<distance) {distance=d;result=i;}
            }
            return result;
        }

        void PlanWalkingRoute()
        {
            if(navigationDirty || walkable==null) {
                Physics.SyncTransforms();walkable=new bool[NavWidth*NavHeight];
                for(int i=0;i<walkable.Length;i++) {
                    var point=NavigationPoint(i);
                    walkable[i]=!Physics.CheckCapsule(point+Vector3.up*.52f,point+Vector3.up*1.65f,.38f,~((1<<29)|(1<<30)|(1<<31)),QueryTriggerInteraction.Ignore);
                }
                navigationDirty=false;navigationFrom=-1;
            }
            int from=ClosestNavigationNode(managerRoot.position);
            if(from==navigationFrom) return;
            navigationFrom=from;navigationPoints.Clear();
            int to=ClosestNavigationNode(StationPoint(destinationPlace,destinationIndex));
            if(from<0 || to<0) return;
            var previous=new int[walkable.Length];for(int i=0;i<previous.Length;i++) previous[i]=-1;
            var queue=new Queue<int>();queue.Enqueue(from);previous[from]=from;
            while(queue.Count>0 && previous[to]<0) {
                int node=queue.Dequeue(),x=node%NavWidth,z=node/NavWidth;
                foreach(int next in new[]{x>0?node-1:-1,x<NavWidth-1?node+1:-1,z>0?node-NavWidth:-1,z<NavHeight-1?node+NavWidth:-1}) {
                    if(next<0 || !walkable[next] || previous[next]>=0) continue;
                    previous[next]=node;queue.Enqueue(next);
                }
            }
            if(previous[to]<0) return;
            var path=new List<Vector3>();
            for(int node=to;;node=previous[node]) {path.Add(NavigationPoint(node));if(node==from)break;}
            path.Reverse();navigationPoints.Add(path[0]);
            for(int i=1;i<path.Count-1;i++)
                if((path[i]-path[i-1]).normalized!=(path[i+1]-path[i]).normalized) navigationPoints.Add(path[i]);
            if(path.Count>1) navigationPoints.Add(path[path.Count-1]);
        }

        void UpdateNavigationLine()
        {
            if(navigationLine==null) return;
            navigationLine.enabled=managerMode && hasDestination;if(!navigationLine.enabled) return;
            PlanWalkingRoute();
            navigationLine.enabled=navigationPoints.Count>0;
            navigationLine.positionCount=navigationPoints.Count+1;
            navigationLine.SetPosition(0,new Vector3(managerRoot.position.x,.14f,managerRoot.position.z));
            for(int i=0;i<navigationPoints.Count;i++) navigationLine.SetPosition(i+1,navigationPoints[i]+Vector3.up*.14f);
        }
    }
}
