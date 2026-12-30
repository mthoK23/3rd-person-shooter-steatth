using UnityEngine;
using UnityEngine.AI;

namespace Field
{
    public enum Role { Patrol, Investigate, Search, Engage, Flank, Block, Cover }

    public sealed class Tactics
    {
        struct Sample
        {
            public Vector2Int cell;
            public bool valid, walkable;
            public Vector3 point;
        }

        readonly Sample[] cache = new Sample[1024];
        readonly NavMeshPath path = new();
        readonly Vector3?[] slots;
        Vector2Int focus;
        int cursor, budget;
        public int Paths, Rays, Changes, Points;

        public Tactics(int count) => slots = new Vector3?[count];
        public Vector3? Slot(int id) => slots[id];
        public void Release(int id) => slots[id] = null;

        static Vector2Int Cell(Vector3 p) => new(Mathf.RoundToInt(p.x / 2), Mathf.RoundToInt(p.z / 2));

        bool SampleAt(Vector2Int cell, out Vector3 p)
        {
            int key = (cell.x & 31) + ((cell.y & 31) << 5);
            ref Sample s = ref cache[key];
            if (!s.valid || s.cell != cell)
            {
                if (!s.valid) Points++;
                s.valid = true;
                s.cell = cell;
                s.walkable = NavMesh.SamplePosition(new Vector3(cell.x*2,0,cell.y*2),out var hit,1.35f,1);
                s.point = hit.position;
            }
            p = s.point;
            return s.walkable;
        }

        public void Begin(Vector3 player, int limit)
        {
            budget = limit;
            Paths = Rays = Changes = 0;
            var cell = Cell(player);
            if (cell != focus) { focus = cell; cursor = 0; }
            for (int i=0; i<4 && cursor<121; i++,cursor++)
                SampleAt(focus + new Vector2Int(cursor%11-5,cursor/11-5),out _);
        }

        public bool Free(int id, Vector3 p)
        {
            for (int i=0; i<slots.Length; i++)
                if (id != i && slots[i].HasValue && (slots[i].Value-p).sqrMagnitude < 3.24f) return false;
            return true;
        }

        public bool TryApproach(NavMeshAgent agent,Vector3 goal,out bool issued)
        {
            issued=false;
            if (budget<=0 || !agent.isOnNavMesh) return false;
            issued=true;
            budget--;
            Paths++;
            return NavMesh.SamplePosition(goal,out var hit,.65f,1) &&
                agent.CalculatePath(hit.position,path) && path.status==NavMeshPathStatus.PathComplete && agent.SetPath(path);
        }

        public bool Move(int id, NavMeshAgent agent, Role role, Vector3 memory, Vector3 direction, int step)
        {
            if (budget <= 0 || !agent.isOnNavMesh) return false;
            Vector3 origin = agent.transform.position, best = default;
            float score = float.NegativeInfinity;
            Vector3 approach = (origin-memory).normalized;
            Vector3 axis = direction.sqrMagnitude > .01f ? direction.normalized : Vector3.forward;
            Vector3 goal = role switch
            {
                Role.Block => memory + axis*7,
                Role.Flank => memory + Quaternion.Euler(0,id%2==0?80:-80,0)*approach*8,
                Role.Engage => memory + approach*10,
                Role.Cover => origin,
                Role.Search => memory + Quaternion.Euler(0,id*137+step*97,0)*axis*4,
                _ => memory
            };
            for (int i=0; i<9; i++)
            {
                int n = (i + step) % 9;
                var offset = new Vector2Int(n%3-1,n/3-1);
                if (role == Role.Cover) offset *= 2;
                if (!SampleAt(Cell(goal)+offset,out var p) || !Free(id,p)) continue;
                float value = -(p-goal).sqrMagnitude - .08f*(p-origin).sqrMagnitude;
                if (role == Role.Cover || role == Role.Engage || role == Role.Block)
                {
                    Rays++;
                    bool wall = Physics.Linecast(p+Vector3.up*1.05f,memory+Vector3.up*1.25f,1);
                    if (role == Role.Block)
                        value += NavMesh.FindClosestEdge(p,out var edge,1) && edge.distance < 1.8f ? 10 : 0;
                    else if (wall == (role == Role.Cover)) value += 50;
                }
                if (slots[id].HasValue && (slots[id].Value-p).sqrMagnitude < .1f) value += 3;
                if (value > score) { best = p; score = value; }
            }
            if (float.IsNegativeInfinity(score)) return false;
            if (slots[id] == best && (agent.hasPath || (best-origin).sqrMagnitude < .8f)) return true;
            budget--;
            Paths++;
            if (!agent.CalculatePath(best,path) || path.status != NavMeshPathStatus.PathComplete || !agent.SetPath(path))
            {
                Release(id);
                return false;
            }
            slots[id] = best;
            Changes++;
            return true;
        }
    }
}
