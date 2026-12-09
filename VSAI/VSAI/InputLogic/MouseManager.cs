using Zyrex.Class;
using Zyrex.MouseMovementLibraries.GHubSupport;
using Class;
using MouseMovementLibraries.ArduinoSupport;
using System.Drawing;
using System.Runtime.InteropServices;

namespace InputLogic
{
    internal class MouseManager
    {
        private static readonly double ScreenWidth = WinAPICaller.ScreenWidth;
        private static readonly double ScreenHeight = WinAPICaller.ScreenHeight;

        private static DateTime LastClickTime = DateTime.MinValue;
        private static bool isSpraying = false;

        private const uint MOUSEEVENTF_LEFTDOWN = 0x0002;
        private const uint MOUSEEVENTF_LEFTUP = 0x0004;
        private const uint MOUSEEVENTF_MOVE = 0x0001;

        private static double previousStepX = 0;
        private static double previousStepY = 0;
        public static double smoothingFactor = 0.5;
        public static bool IsEMASmoothingEnabled = false;

        private static readonly System.Diagnostics.Stopwatch _aimClock = System.Diagnostics.Stopwatch.StartNew();

        private const double SensitivityRatePerUnit = 0.105;

        private const double MaxAimDeltaSeconds = 0.03;

        private static double _errorRef = 0;
        private const double SpikeRatio = 3.0;
        private const double SpikeMinPx = 150.0;
        private const double SpikeDampFactor = 0.25;
        private const double ErrorRefSmoothing = 0.25;

        private const double MaxStepScreenFraction = 0.35;

        private static double _residualX = 0;
        private static double _residualY = 0;

        private const double OnTargetDeadzonePx = 6.0;

        private static double EmaSmoothing(double previousValue, double currentValue, double smoothingFactor) => (currentValue * smoothingFactor) + (previousValue * (1 - smoothingFactor));

        private static (Action down, Action up) GetMouseActions()
        {
            string mouseMovementMethod = AimSettings.MouseMovementMethod;
            Action mouseDownAction;
            Action mouseUpAction;

            switch (mouseMovementMethod)
            {
                case "LG HUB":
                    mouseDownAction = () => LGMouse.Move(1, 0, 0, 0);
                    mouseUpAction = () => LGMouse.Move(0, 0, 0, 0);
                    break;
                case "Arduino":
                    mouseDownAction = () => ArduinoManager.SendClick(true);
                    mouseUpAction = () => ArduinoManager.SendClick(false);
                    break;
                default:
                    mouseDownAction = () => { };
                    mouseUpAction = () => { };
                    break;
            }

            return (mouseDownAction, mouseUpAction);
        }

        public static async Task DoTriggerClick(RectangleF? detectionBox = null)
        {

            if (!AimSettings.ConstantAiTracking &&
                !(InputBindingManager.IsHoldingBinding("Aim Keybind") || InputBindingManager.IsHoldingBinding("Second Aim Keybind")))
            {
                ResetSprayState();
                return;
            }

            if (AimSettings.SprayMode)
            {
                if (AimSettings.CursorCheck)
                {
                    Point mousePos = WinAPICaller.GetCursorPosition();

                    if (detectionBox.HasValue && !detectionBox.Value.Contains(mousePos.X, mousePos.Y))
                    {
                        if (isSpraying) ReleaseMouseButton();
                        return;
                    }
                }

                int timeSinceLastSprayClick = (int)(DateTime.UtcNow - LastClickTime).TotalMilliseconds;
                int sprayDelayMs = AimSettings.SprayClickDelayMilliseconds;
                const int clickDownDuration = 20;

                if (timeSinceLastSprayClick < sprayDelayMs && LastClickTime != DateTime.MinValue)
                {
                    return;
                }

                var (sprayMouseDown, sprayMouseUp) = GetMouseActions();

                sprayMouseDown.Invoke();
                isSpraying = true;
                await Task.Delay(clickDownDuration);
                sprayMouseUp.Invoke();

                LastClickTime = DateTime.UtcNow;
                return;
            }

            int timeSinceLastClick = (int)(DateTime.UtcNow - LastClickTime).TotalMilliseconds;
            int triggerDelayMilliseconds = AimSettings.AutoTriggerDelayMilliseconds;
            const int clickDelayMilliseconds = 20;

            if (timeSinceLastClick < triggerDelayMilliseconds && LastClickTime != DateTime.MinValue)
            {
                return;
            }

            var (mouseDown, mouseUp) = GetMouseActions();

            mouseDown.Invoke();
            await Task.Delay(clickDelayMilliseconds);
            mouseUp.Invoke();

            LastClickTime = DateTime.UtcNow;
        }

        #region Spray Mode Methods
        public static void HoldMouseButton()
        {
            if (isSpraying) return;

            var (mouseDown, _) = GetMouseActions();
            mouseDown.Invoke();
            isSpraying = true;
        }

        public static void ReleaseMouseButton()
        {
            if (!isSpraying) return;

            var (_, mouseUp) = GetMouseActions();
            mouseUp.Invoke();
            isSpraying = false;
        }

        public static void ResetSprayState()
        {
            if (isSpraying)
            {
                ReleaseMouseButton();
            }
        }
        #endregion

        public static void MoveCrosshair(int detectedX, int detectedY)
        {
            int halfScreenWidth = (int)ScreenWidth / 2;
            int halfScreenHeight = (int)ScreenHeight / 2;

            int targetX = detectedX - halfScreenWidth;
            int targetY = detectedY - halfScreenHeight;

            if (AimSettings.XAxisOnly)
                targetY = 0;

            double centerDistance = Math.Sqrt((double)targetX * targetX + (double)targetY * targetY);
            if (centerDistance <= OnTargetDeadzonePx)
            {
                _residualX = 0;
                _residualY = 0;
                previousStepX = 0;
                previousStepY = 0;
                _errorRef = 0;
                if (!AimSettings.AutoTrigger)
                    ResetSprayState();
                return;
            }

            double dt = _aimClock.Elapsed.TotalSeconds;
            _aimClock.Restart();
            if (dt <= 0) dt = 0.001;
            if (dt > MaxAimDeltaSeconds) dt = MaxAimDeltaSeconds;

            double rate = AimSettings.MouseSensitivity * SensitivityRatePerUnit;
            double sensGain = Math.Clamp(1.0 - Math.Exp(-rate * dt), 0.0, 1.0);

            double stepXd = targetX * sensGain;
            double stepYd = targetY * sensGain;

            if (IsEMASmoothingEnabled)
            {
                stepXd = EmaSmoothing(previousStepX, stepXd, smoothingFactor);
                stepYd = EmaSmoothing(previousStepY, stepYd, smoothingFactor);
            }
            previousStepX = stepXd;
            previousStepY = stepYd;

            if (Math.Sign(stepXd) != Math.Sign((double)targetX)) stepXd = 0;
            if (Math.Sign(stepYd) != Math.Sign((double)targetY)) stepYd = 0;

            if (Math.Abs(stepXd) > Math.Abs(targetX)) stepXd = targetX;
            if (Math.Abs(stepYd) > Math.Abs(targetY)) stepYd = targetY;

            bool suspectSpike = _errorRef > 1.0
                                && centerDistance > SpikeMinPx
                                && centerDistance > _errorRef * SpikeRatio;
            if (suspectSpike)
            {
                stepXd *= SpikeDampFactor;
                stepYd *= SpikeDampFactor;
            }
            _errorRef = _errorRef <= 0
                ? centerDistance
                : _errorRef + (centerDistance - _errorRef) * ErrorRefSmoothing;

            double stepMag = Math.Sqrt(stepXd * stepXd + stepYd * stepYd);
            double maxStep = ScreenHeight * MaxStepScreenFraction;
            if (stepMag > maxStep && stepMag > 0)
            {
                double scale = maxStep / stepMag;
                stepXd *= scale;
                stepYd *= scale;
            }

            stepXd += _residualX;
            stepYd += _residualY;
            int totalX = (int)stepXd;
            int totalY = (int)stepYd;
            _residualX = stepXd - totalX;
            _residualY = stepYd - totalY;

            while (totalX != 0 || totalY != 0)
            {
                int moveX = totalX;
                int moveY = totalY;
                bool needsChunking = false;

                if (AimSettings.MouseMovementMethod == "LG HUB" ||
                    AimSettings.MouseMovementMethod == "Arduino")
                {

                    moveX = Math.Clamp(totalX, -127, 127);
                    moveY = Math.Clamp(totalY, -127, 127);
                    needsChunking = true;
                }

                switch (AimSettings.MouseMovementMethod)
                {
                    case "LG HUB":
                        LGMouse.Move(0, moveX, moveY, 0);
                        break;

                    case "Arduino":
                        ArduinoManager.SendMove(moveX, moveY);
                        break;
                }

                totalX -= moveX;
                totalY -= moveY;

                if (needsChunking && (totalX != 0 || totalY != 0))
                {

                    System.Threading.Thread.Sleep(1);
                }
            }

            if (!AimSettings.AutoTrigger)
            {
                ResetSprayState();
            }
        }
    }
}
