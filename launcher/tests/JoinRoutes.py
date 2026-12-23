"""Pass UEMM/gui as an argument. UEMM's real Python join routes run with
mocked windows, launch results and network. No DLLs, game or player data."""
from pathlib import Path
import sys
import unittest
from unittest.mock import Mock, patch

if __name__ == '__main__' and len(sys.argv) > 1:
    sys.path.insert(0, str(Path(sys.argv.pop(1)).resolve()))
sys.path.insert(0, str(Path(__file__).resolve().parents[1]))
import PartyExtras
import exanima_coop_gui
from exanima_coop_gui import app

class JoinRoutes(unittest.TestCase):
    def run_route(self, route, close, enabled=True, always=False):
        self.assertEqual(exanima_coop_gui.__version__, '0.7.1')
        log = 'C:/Test/Profile/ExanimaCoop/ClientSaves/Exanima/exanima-coop.log'
        result = dict(ok=True, log=log, log_from=14298, pid=1754, instance=1)
        api = Mock()
        api.start_join.return_value = result
        launch = api.start_join
        api.download_save.return_value = dict(ok=True)
        def setup(form):
            form.api = api
            form.s = dict(extras={PartyExtras.KEY:enabled},last_body={})
            if always:
                form.s['extras'][PartyExtras.ALWAYS_KEY] = True
            form.roster_addr = 'local'
            form.view = 'running'
            form.v_join_pw = Mock()
            form.v_join_pw.get.return_value = ''
            form.v_close = Mock()
            form.v_close.get.return_value = close
            form.run_bg = lambda work, ready: ready(work())
            form._common_opts = lambda: dict(extras=app.XT.launch_values(form.s,'join'))
            for n in ('save_settings','_flow_mode','_show_running','_show_view','set_actions',
                      '_on_close','root','_run_state','run_title','run_sub','q','pr_title',
                      'pr_sub','pr_bar','pr_bytes','pr_pct','pr_status'):
                setattr(form,n,Mock())
        with patch.object(app.App,'__init__',setup),patch.object(PartyExtras.subprocess,'Popen') as spawn:
            spawn.return_value.poll.return_value = None
            form = PartyExtras.extend(app,'X:/Test/Start-Hellmode-Coop.exe')()
            if route == 'steam':
                form._do_play_new(dict(steam=True),addr='local')
            elif route == 'direct':
                form._do_play_new(dict(menu_join=True),manual_addr='local')
            else:
                form._do_play(dict(name='Guest',char_id=0x40000003))
            launch.assert_called_once()
            self.assertEqual(form.game['pid'],1754)
            self.assertEqual(form.game['mode'],'join')
            self.assertEqual(form.game['pos'],14298)
            self.assertEqual(form._on_close.called,close)
            self.assertNotIn(PartyExtras.KEY,launch.call_args.args[0]['extras'])
            self.assertNotIn(PartyExtras.ALWAYS_KEY,launch.call_args.args[0]['extras'])
            if not enabled:
                spawn.assert_not_called()
                return
            spawn.assert_called_once()
            args,opts=spawn.call_args
            self.assertEqual(args[0][1:],['--party-hud','join','1754'])
            self.assertEqual(opts['env']['HELLMODE_HUD_ALWAYS'],'1' if always else '0')
            self.assertEqual(opts['env']['HELLMODE_HUD_LOG'],log)
            self.assertEqual(opts['env']['HELLMODE_HUD_FROM'],'14298')

    def test_steam(self): self.run_route('steam',False)
    def test_manual(self): self.run_route('direct',False)
    def test_possess(self): self.run_route('download',False)
    def test_close_on_launch(self): self.run_route('steam',True)
    def test_steam_always(self): self.run_route('steam',True,always=True)
    def test_direct_always(self): self.run_route('direct',False,always=True)
    def test_disabled(self): self.run_route('steam',True,False)

if __name__ == '__main__':
    unittest.main()
