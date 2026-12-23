import sys
import unittest
from pathlib import Path
from types import SimpleNamespace
from unittest.mock import patch, Mock

sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import PartyExtras as mod

class Base:
    def __init__(self):
        self.s = {}
        self.api = SimpleNamespace(start_host=lambda opts: None, start_join=lambda result: result)
    def _on_started(self, result, mode, body=None):
        return result

class Clients(unittest.TestCase):
    def setUp(self):
        self.binary = 'X:/With spaces/Start-Hellmode-Coop.exe'
        self.form = mod.extend(SimpleNamespace(App=Base), self.binary)()
        self.ok = dict(ok=True, pid=113)

    @patch.object(mod.subprocess, 'Popen')
    def test_worker_and_callback(self, spawn):
        spawn.return_value.poll.return_value = None
        self.assertIs(self.form.api.start_join(self.ok), self.ok)
        spawn.assert_called_once()
        args, opts = spawn.call_args
        self.assertEqual(args[0], [self.binary,'--party-hud','join','113'])
        self.assertEqual(opts['cwd'], 'X:/With spaces')
        self.assertTrue(opts['close_fds'])
        self.assertIs(self.form._on_started(self.ok, 'client'), self.ok)
        self.assertEqual(spawn.call_count, 1)
        spawn.return_value.poll.return_value = 0
        self.form.api.start_join(self.ok)
        self.assertEqual(spawn.call_count, 2)

    @patch.object(mod.subprocess, 'Popen')
    def test_failure_disabled(self, spawn):
        self.form.api.start_join(dict(ok=False))
        self.form.s = {'extras': {mod.KEY:False}}
        self.form.api.start_join(self.ok)
        self.form._on_started(self.ok,'join')
        spawn.assert_not_called()

    @patch.object(mod.subprocess, 'Popen')
    def test_retry(self, spawn):
        spawn.side_effect = [OSError(), None]
        self.assertIs(self.form.api.start_join(self.ok), self.ok)
        self.form._on_started(self.ok,'join')
        self.assertEqual(spawn.call_count, 2)

    def test_command(self):
        for pid in (-1,None,2**32,'invalid'):
            cmd = mod.overlay_command(self.binary,{},dict(ok=True,pid=pid,hellmode_night_host=True),'client')
            self.assertEqual(cmd[2:], ['join','0'])
        self.assertEqual(mod.overlay_command(self.binary,{},dict(ok=True,pid=1,hellmode_night_host=True),'host')[2:],['host','1','night'])
        self.assertIsNone(mod.overlay_command(self.binary,{},self.ok,'other'))

    def test_session_log(self):
        env = mod.session_env(dict(log='test.log',log_from=100,token='ignore'))
        self.assertEqual(env['HELLMODE_HUD_LOG'], 'test.log')
        self.assertEqual(env['HELLMODE_HUD_FROM'], '100')
        self.assertEqual(mod.session_env(dict(log_from=-3))['HELLMODE_HUD_FROM'], '0')
        self.assertEqual(mod.session_env(dict(log='ab'+chr(0)))['HELLMODE_HUD_LOG'], '')

    @patch.object(mod.subprocess, 'Popen')
    def test_new_game_while_old_process_exits(self, spawn):
        spawn.return_value.poll.return_value = None
        self.form.api.start_join(self.ok)
        self.form.api.start_join(dict(ok=True, pid=517))
        self.assertEqual(spawn.call_count, 2)

    def test_strict_visibility_default(self):
        for value in (None, False, 'true', 1):
            settings = {'extras': {mod.ALWAYS_KEY:value}}
            self.assertFalse(mod.always_visible(settings))
        self.assertEqual(mod.session_env({})['HELLMODE_HUD_ALWAYS'], '0')

    @patch.object(mod.subprocess, 'Popen')
    def test_host_visibility_setting(self, spawn):
        self.form.s = {'extras': {mod.ALWAYS_KEY:True}}
        self.form._on_started(self.ok,'host')
        self.assertEqual(spawn.call_args.kwargs['env']['HELLMODE_HUD_ALWAYS'], '1')

    @patch.object(mod.subprocess, 'Popen')
    def test_master_switch_wins(self, spawn):
        self.form.s = {'extras': {mod.ALWAYS_KEY:True,mod.KEY:False}}
        self.form._on_started(self.ok,'host')
        self.form.api.start_join(self.ok)
        spawn.assert_not_called()

    def test_embedded(self):
        self.assertNotIn('"',Path(mod.__file__).read_text(encoding='utf8'))

if __name__ == '__main__':
    unittest.main()
