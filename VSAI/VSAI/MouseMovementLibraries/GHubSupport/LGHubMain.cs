using Other;
using System.Windows;

namespace Zyrex.MouseMovementLibraries.GHubSupport
{
    internal class LGHubMain
    {
        public bool Load()
        {
            if (!RequirementsManager.CheckForGhub())
            {
                MessageBox.Show("Unfortunately, LG HUB Mouse is not here.", "Zyrex");
                return false;
            }

            if (RequirementsManager.IsMemoryIntegrityEnabled())
            {
                try
                {
                    if (LGMouse.Open())
                    {
                        LGMouse.Close();
                        return true;
                    }
                    else
                    {
                        MessageBox.Show("Failed to open Logitech G HUB virtual device. The driver might not be installed or running properly.", "Zyrex");
                        return false;
                    }
                }
                catch (Exception ex)
                {
                    MessageBox.Show("Unfortunately, LG HUB Mouse Movement mode cannot be ran sufficiently.\n" + ex.ToString(), "Zyrex");
                    return false;
                }
            }
            else
            {
                MessageBox.Show("Memory Integrity is enabled. Please disable it to use LG HUB Mouse Movement mode.", "Zyrex");
                return false;
            }
        }
    }
}