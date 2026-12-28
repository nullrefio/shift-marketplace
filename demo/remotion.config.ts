import { Config } from '@remotion/cli/config';
import fs from 'node:fs';
// In the cloud workspace Remotion uses the pre-installed headless shell; elsewhere it downloads its own.
const cloud = '/opt/pw-browsers/chromium_headless_shell-1243/chrome-linux64/headless_shell';
if (fs.existsSync(cloud)) Config.setBrowserExecutable(cloud);
Config.setOverwriteOutput(true);
Config.setChromiumOpenGlRenderer('swangle');
