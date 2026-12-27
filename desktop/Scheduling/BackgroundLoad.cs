using System;

sealed class BackgroundLoad
{
    double last;
    int session;
    long start;
    uint state;
    public void Reset()
    {
        last = double.NegativeInfinity;
        session = 0;
        start = 0;
        state = 0;
    }

    public bool Observe(int main, bool enabled, double now, double system, double web, long created = 0)
    {
        if (main <= 0 || !enabled)
        {
            Reset();
            return false;
        }

        if (main != session || created != start)
        {
            Reset();
            session = main;
            start = created;
        }

        if (now - last >= 2)
        {
            last = now;
            state = Native.live_pressure(state, system, web);
        }

        return state >= 2;
    }
}
