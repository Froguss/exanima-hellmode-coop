# Private scratch profile and mocked game startup. No game, invitations or network.
import os
import sys
import json
import traceback
import tempfile


def exercise(binary, argv):
    from exanima_coop_gui import app, settings
    assert argv == ['--game-dir', os.environ['TEST_GAME_PATH']]
    assert binary == os.environ['TEST_BINARY']
    assert os.path.commonpath([os.environ['APPDATA'], settings.settings_path()]) == os.environ['APPDATA']
    test_root = app.tk.Tk()
    test_root.withdraw()
    saved = os.environ.get('TEST_SOURCE_PROFILE')
    if saved and os.path.isfile(saved):
        with open(saved, encoding='utf-8-sig') as source:
            prior = json.load(source)
        sample = {k: prior[k] for k in ('licence_accepted', 'risk_ack', 'notice_seen') if k in prior}
        sample['update_check'] = False
        if len(sample) == 4:
            assert settings.save(sample)

            class Full(app.App):
                def _check_game(self):
                    pass

                def _start_update_check(self):
                    pass

            full = Full(test_root, app.Options(argv))
            assert hasattr(full, 'extras_panel')
            full._show_view('host')
            full._show_extras(True)
            test_root.update_idletasks()
            assert full.extras_shown and full.extras_panel.winfo_manager() == 'pack'
            assert list(full.extras_rows) == ['start_torch', 'party_loyal', KEY, ALWAYS_KEY, NV_KEY]
            for name in (KEY,ALWAYS_KEY,'party_loyal',NV_KEY):
                row = full.extras_rows[name]
                assert row.winfo_reqwidth() <= full.extras_panel.winfo_reqwidth()
                assert row.winfo_manager() == 'pack'
            full.extras_rows[KEY]._toggle()
            assert not enabled(settings.load())
            full._show_extras(False)
            full._show_view('join')
            full._show_extras(True)
            assert not full.extras_vars[KEY].get()
            full.extras_rows[KEY]._toggle()
            assert enabled(settings.load())
            result.write('PASS: full UEMM Extras panel, native save_settings and route changes.\n')
    calls = []
    original = app.App.__bases__[0]

    class Form(app.App):
        def __init__(self):
            self.root = test_root
            self.s = settings.load()
            self._build_extras(test_root)

        def save_settings(self):
            assert settings.save(self.s)

    try:
        original._on_started = lambda self, result, mode, body=None: calls.append(('continued', result, mode, body))
        subprocess.Popen = lambda args, **kwargs: calls.append(('hud', args, kwargs))
        assert enabled({}) is True
        assert enabled({'extras': {KEY: False}}) is False
        first = Form()
        assert list(first.extras_rows) == ['start_torch', 'party_loyal', KEY, ALWAYS_KEY, NV_KEY]
        assert not first.extras_vars[NV_KEY].get()
        assert not first.extras_vars[ALWAYS_KEY].get()
        assert first.extras_rows[ALWAYS_KEY].label.cget('text') == 'Always visible'
        first.extras_rows[ALWAYS_KEY]._toggle()
        assert always_visible(settings.load())
        first.extras_rows[NV_KEY]._toggle()
        assert first.extras_rows[KEY].label.cget('text') == 'Party frames'
        assert first.extras_vars[KEY].get()
        first.extras_rows['party_loyal']._toggle()
        first.extras_rows[KEY]._toggle()
        second = Form()
        assert second.extras_vars['party_loyal'].get() and not second.extras_vars['start_torch'].get()
        assert not second.extras_vars[KEY].get()
        assert second.extras_vars[NV_KEY].get()
        for role in ('host','join'):
            assert KEY not in app.XT.launch_values(second.s,role)
            assert ALWAYS_KEY not in app.XT.launch_values(second.s,role)
            assert NV_KEY not in app.XT.launch_values(second.s,role)
            second._on_started({'ok':True, 'pid':306},role)
            assert calls.pop()[0]=='continued' and not calls
        second.extras_rows[KEY]._toggle()
        third = Form()
        assert third.extras_vars[ALWAYS_KEY].get()
        assert third.extras_vars[KEY].get() and third.extras_vars['party_loyal'].get()
        for role in ('host','join'):
            third._on_started({'ok':False},role)
            assert calls.pop()[0]=='continued' and not calls
            started = {'ok':True,'pid':5032}
            body = {'new':True}
            third._on_started(started,role,body)
            assert calls.pop()==('continued',started,role,body)
            kind, command, options = calls.pop()
            assert kind=='hud' and command==[binary,'--party-hud',role,'5032']
            assert options['env']['HELLMODE_HUD_ALWAYS']=='1'
            assert options['cwd']==os.path.dirname(binary)
            assert not calls
        assert overlay_command(binary,{}, {'ok':True},'host')[-1]=='0'
        assert overlay_command(binary,{}, {'ok':True},'other') is None
        launches = []
        def launch(opts):
            launches.append(opts)
            return {'ok': True, 'pid': 461}
        def prepare(cmd, **kwargs):
            calls.append(cmd)
            return subprocess.CompletedProcess(cmd, 0)
        subprocess.run = prepare
        for n in (1, 2, 3, 4):
            opts = dict(players=n, game_dir='base', extras={'party_loyal': True})
            start_host(binary, launch, opts, False)
            assert launches.pop() is opts and not calls
            reply = start_host(binary, launch, opts, True)
            got = launches.pop()
            if n == 1:
                assert got is opts and not calls
                continue
            assert calls.pop() == [binary, '--night-vision', str(n)]
            assert got == dict(opts, game_dir=os.path.join(os.path.dirname(binary), 'NightVision', 'Game'))
            assert opts['game_dir'] == 'base'
            assert overlay_command(binary, {}, reply, 'host')[-1] == 'night'
            assert overlay_command(binary, {}, reply, 'join')[-1] == '461'
        subprocess.run = lambda cmd, **kw: subprocess.CompletedProcess(cmd, 1)
        assert not start_host(binary, launch, opts, True)['ok'] and not launches
        third.extras_rows[ALWAYS_KEY]._toggle()
        assert not always_visible(settings.load())
        assert not Form().extras_vars[ALWAYS_KEY].get()
        third.extras_rows[NV_KEY]._toggle()
        assert not night_enabled(settings.load()) and enabled(settings.load())
        result.write('PASS: night vision settings, host counts, join isolation and preparation failure.\n')
    finally:
        test_root.destroy()
    return 0


def check():
    from exanima_coop_gui import app
    app.main = lambda argv: exercise(sys.argv[1], argv)
    with tempfile.TemporaryDirectory(dir=os.environ['APPDATA']) as isolated:
        os.environ['APPDATA'] = isolated
        return run()


if __name__ == '__main__':
    with open(os.environ['TEST_RESULT'], 'w', encoding='utf-8') as result:
        try:
            assert check() == 0
            result.write('PASS: native widgets, stored on/off, unchanged stock choices, host and join callbacks, failed launches, and paths with spaces.')
        except Exception:
            traceback.print_exc(file=result)
            sys.exit(1)
