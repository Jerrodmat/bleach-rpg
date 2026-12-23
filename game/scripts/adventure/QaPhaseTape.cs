using Godot;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using System.Threading;

namespace Adventure;

// File contains only bounded preview-only timing. No actor/customer/player names or input strings.
internal enum QaPhase { ReleaseAccepted, RegaliaWear, RegaliaSculpt, AbilityEffect, GetsugaBuild, InkMeshSpawn, DojoReset, DojoEnter }
internal sealed class QaPhaseTape
{
    internal const int Limit=512;
    // Absolute monotonic ticks: converted to F9-relative signed values AFTER capture.
    internal readonly record struct Row(QaPhase Phase,ulong Start,ulong End,long AllocBytes,int Gc0,int Gc1,int Gc2);
    static QaPhaseTape? active;
    readonly object gate=new();
    readonly Row[] rows;
    readonly int ownerThread;
    int count,dropped,open;
    bool closed;
    internal QaPhaseTape(int capacity=Limit)
    {
        rows=new Row[Math.Clamp(capacity,1,Limit)];
        ownerThread=System.Environment.CurrentManagedThreadId;
    }
    internal static bool IsArmed=>Volatile.Read(ref active)!=null;
    // Called ONLY from genuine, gated QaCapture F9 start. Fixture never arms a real global tape.
    internal bool Arm()=>Interlocked.CompareExchange(ref active,this,null)==null;

    internal static Scope Measure(QaPhase phase)
    {
        var tape=Volatile.Read(ref active);
        if(tape==null || System.Environment.CurrentManagedThreadId!=tape.ownerThread)return default;
        lock(tape.gate)
        {
            if(tape.closed)return default;
            tape.open++;
        }
        return new Scope(tape,phase,Time.GetTicksUsec(),GC.GetAllocatedBytesForCurrentThread(),
            GC.CollectionCount(0),GC.CollectionCount(1),GC.CollectionCount(2));
    }

    // Readonly stack/value-type guard avoids allocating an IDisposable/delegate per cast.
    // Use only in using-var / using statement; never copy or explicitly dispose it twice.
    internal readonly struct Scope : IDisposable
    {
        readonly QaPhaseTape? tape;
        readonly QaPhase phase;
        readonly ulong started;
        readonly long bytes;
        readonly int gc0,gc1,gc2;
        internal Scope(QaPhaseTape t,QaPhase p,ulong begun,long allocated,int g0,int g1,int g2)
        {tape=t;phase=p;started=begun;bytes=allocated;gc0=g0;gc1=g1;gc2=g2;}
        public void Dispose()
        {
            if(tape==null || System.Environment.CurrentManagedThreadId!=tape.ownerThread)return;
            // Timestamp before metric collection so duration isn't padded by these reads.
            ulong ended=Time.GetTicksUsec();
            var row=new Row(phase,started,ended,Math.Max(0L,GC.GetAllocatedBytesForCurrentThread()-bytes),
                GC.CollectionCount(0)-gc0,GC.CollectionCount(1)-gc1,GC.CollectionCount(2)-gc2);
            lock(tape.gate)
            {
                tape.open--;
                tape.RecordCompleted(row);
            }
        }
    }

    // Also directly exercised by the pure fixture without arming or writing any files.
    internal void RecordCompleted(Row row)
    {
        lock(gate)
        {
            if(closed)return;
            if(count>=rows.Length){dropped++;return;}
            rows[count++]=row;
        }
    }

    // Called before any write. If another live span overlaps sample end,
    // record it as incomplete; never invent its duration.
    internal (int Count,int Dropped,int Incomplete) Stop()
    {
        Interlocked.CompareExchange(ref active,null,this);
        lock(gate)
        {
            closed=true;
            return(count,dropped,open);
        }
    }

    internal static int NextDraw(long endRelative,IReadOnlyList<ulong> drawEnds)
    {
        if(endRelative<=0)return 0; // before / on the first FramePostDraw baseline stamp
        int low=0,high=drawEnds.Count;
        while(low<high)
        {
            int mid=low+(high-low)/2;
            if(drawEnds[mid]<(ulong)endRelative)low=mid+1;else high=mid;
        }
        return low==drawEnds.Count?-1:low+1; // one-based F9 CSV interval index
    }
    internal string Csv(ulong frameOrigin,IReadOnlyList<ulong> drawEnds)
    {
        lock(gate)
        {
            if(!closed)throw new InvalidOperationException("Stop QA tape before formatting.");
            var result=new StringBuilder("phase,start_us,end_us,duration_us,next_framepostdraw_index,next_framepostdraw_elapsed_us,thread_alloc_bytes,process_gc0_delta,process_gc1_delta,process_gc2_delta\n");
            // Rows finish in nesting order; timestamps permit correct overlap attribution.
            for(int i=0;i<count;i++)
            {
                var row=rows[i];
                long start=(long)row.Start-(long)frameOrigin;
                long end=(long)row.End-(long)frameOrigin;
                int next=NextDraw(end,drawEnds);
                long nextElapsed=next>0?(long)drawEnds[next-1]:next==0?0:-1;
                result.Append(CultureInfo.InvariantCulture,
                    $"{row.Phase},{start},{end},{row.End-row.Start},{next},{nextElapsed},{row.AllocBytes},{row.Gc0},{row.Gc1},{row.Gc2}\n");
            }
            return result.ToString();
        }
    }
}
