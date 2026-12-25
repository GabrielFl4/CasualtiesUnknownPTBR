namespace CasualtiesUnknownPTBR.Welcome
{
    /// <summary>
    /// Se o clique começa na janela, seguro o bloqueio até o quadro seguinte à soltura. Vale até se a
    /// janela sumir no meio do clique.
    /// </summary>
    internal sealed class MenuPointerCapture
    {
        private int _buttons;
        private int _releaseFrame = -1;

        internal bool IsPending(int frame) => _buttons != 0 || _releaseFrame == frame;

        internal bool Evaluate(bool covered, int held, int down, int up, int frame)
        {
            if (covered)
            {
                _buttons |= held | down | up;
            }

            int released = _buttons & (~held | up);
            if (released != 0)
            {
                _buttons &= ~released;
                _releaseFrame = frame;
            }

            return covered || _buttons != 0 || _releaseFrame == frame;
        }
    }
}
