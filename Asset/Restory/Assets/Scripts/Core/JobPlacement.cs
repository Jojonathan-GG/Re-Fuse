using UnityEngine;

namespace Restory
{
    /// <summary>
    /// Session-only placement state for a repair job. Deliberately not part of
    /// JobDto: a reload rebuilds RepairModel from the job fault, so restoring
    /// positions without restoring part state would be inconsistent.
    /// </summary>
    public static class JobPlacement
    {
        public static void StoreDevice(RepairJob job, Vector3 pos, Quaternion rot)
        {
            if (job == null) return;
            job.HasPlacement = true;
            job.DevicePos = pos;
            job.DeviceRot = rot;
        }

        public static bool ApplyDevice(RepairJob job, Transform target)
        {
            if (job == null || target == null || !job.HasPlacement) return false;
            target.position = job.DevicePos;
            target.rotation = job.DeviceRot;
            return true;
        }

        public static void StorePart(RepairJob job, string id, Vector3 pos, Quaternion rot)
        {
            if (job == null || string.IsNullOrEmpty(id)) return;
            var p = Find(job, id);
            if (p == null)
            {
                p = new PartPlacement { id = id };
                job.Parts.Add(p);
            }
            p.pos = pos;
            p.rot = rot;
        }

        public static bool ApplyPart(RepairJob job, string id, Transform target)
        {
            if (job == null || target == null) return false;
            var p = Find(job, id);
            if (p == null) return false;
            target.position = p.pos;
            target.rotation = p.rot;
            return true;
        }

        public static bool TryGetPart(RepairJob job, string id, out Vector3 pos, out Quaternion rot)
        {
            var p = Find(job, id);
            if (p == null)
            {
                pos = Vector3.zero;
                rot = Quaternion.identity;
                return false;
            }
            pos = p.pos;
            rot = p.rot;
            return true;
        }

        public static bool HasPart(RepairJob job, string id)
        {
            return Find(job, id) != null;
        }

        public static void ClearPart(RepairJob job, string id)
        {
            var p = Find(job, id);
            if (p != null) job.Parts.Remove(p);
        }

        private static PartPlacement Find(RepairJob job, string id)
        {
            if (job == null) return null;
            for (int i = 0; i < job.Parts.Count; i++)
                if (job.Parts[i].id == id) return job.Parts[i];
            return null;
        }
    }
}
