# This module runs inside UEMM's bundled Python, in the launcher process only.
# The two native options remain under UEMM's control. No local checkbox
# becomes a game switch or part of the multiplayer protocol.
import os
import subprocess
import sys
import traceback

KEY = 'hellmode_party_frames'
ALWAYS_KEY = 'hellmode_party_always_visible'
ALWAYS_TIP = ('Show party frames outside combat too. Requires Party frames. '
              'Off by default. Saves on this PC for your next game.')
NV_KEY = 'hellmode_night_vision'
NV_TIP = ('Host only. Adds one extra night vision item per additional Max players slot '
          'in containers at the original loot locations. Includes late joiners. '
          'Applies only to newly generated areas.')
LABEL = 'Party frames'
TIP = ('Show teammates’ health, stamina and focus in combat. Select Always visible to keep them on outside combat. '
       'Open a teammate’s inventory to refresh their portrait. '
       'Applies to your screen when you host or join. Takes effect next game.')


def enabled(settings):
    value = (settings.get('extras') or {}).get(KEY)
    return value if isinstance(value, bool) else True


def always_visible(settings):
    return (settings.get('extras') or {}).get(ALWAYS_KEY) is True


def night_enabled(settings):
    return (settings.get('extras') or {}).get(NV_KEY) is True


def start_host(binary, launch, opts, active):
    # Called on UEMM's startup worker using the exact slot count being hosted.
    players = opts['players']
    if not active or players == 1:
        return launch(opts)
    root = os.path.dirname(binary)
    if players not in (2, 3, 4) or subprocess.run(
            [binary, '--night-vision', str(players)], cwd=root, close_fds=True).returncode:
        return {'ok': False, 'kind': 'internal',
                'error': 'Could not prepare extra night vision gear. Hosting cancelled.'}
    result = launch(dict(opts, game_dir=os.path.join(root, 'NightVision', 'Game')))
    return dict(result, hellmode_night_host=True)


def overlay_command(binary, settings, result, mode):
    if mode == 'client':
        mode = 'join'
    if mode not in ('host', 'join') or not result.get('ok') or not enabled(settings):
        return None
    try:
        pid = int(result.get('pid') or 0)
    except (TypeError, ValueError, OverflowError):
        pid = 0
    command = [binary, '--party-hud', mode, str(pid if 0 < pid <= 2147483647 else 0)]
    if mode == 'host' and result.get('hellmode_night_host'):
        command.append('night')
    return command


def session_env(result, settings=None):
    # UEMM returns these for both Steam and manual connections. Supply them
    # only to our child process. Do not forward launch options or credentials.
    env = os.environ.copy()
    env['HELLMODE_HUD_ALWAYS'] = '1' if always_visible(settings or {}) else '0'
    log = result.get('log')
    env['HELLMODE_HUD_LOG'] = log if isinstance(log, str) and chr(0) not in log else ''
    pos = result.get('log_from')
    env['HELLMODE_HUD_FROM'] = str(pos if type(pos) is int and 0 <= pos < 2**63 else 0)
    return env


def extend(app, binary):
    class HellModeLauncher(app.App):
        def __init__(self, *args, **kwargs):
            super().__init__(*args, **kwargs)
            self._hud_process = None
            if self.api is not None:
                join = getattr(self.api, 'start_join', None)
                if callable(join):
                    def start_join(*args, **kwargs):
                        result = join(*args, **kwargs)
                        if isinstance(result, dict):
                            try:
                                self._party_start(result, 'join')
                            except OSError:
                                pass  # Retry on the GUI callback.
                        return result
                    self.api.start_join = start_join
                launch = self.api.start_host
                self.api.start_host = lambda opts: start_host(binary, launch, opts, night_enabled(self.s))

        def _build_extras(self, parent):
            super()._build_extras(parent)
            self._local_extra(KEY, LABEL, TIP, enabled(self.s))
            self._local_extra(ALWAYS_KEY, 'Always visible', ALWAYS_TIP, always_visible(self.s))
            self._local_extra(NV_KEY, 'Extra night vision gear', NV_TIP, night_enabled(self.s))

        def _local_extra(self, key, label, tip, state):
            var = app.tk.BooleanVar(master=self.extras_panel, value=state)
            row = app.CheckBox(self.extras_panel, label, var,
                               command=lambda: self._on_extra(key, var.get()))
            row.pack(anchor='w', pady=app.px(4))
            self.extras_vars[key] = var
            self.extras_rows[key] = row
            self.extras_tips[key] = app.Tooltip(row, tip, also=row.winfo_children(),
                                               below_pointer=True)

        def _party_start(self, result, mode):
            command = overlay_command(binary, self.s, result, mode)
            if not command:
                return
            proc = getattr(self, '_hud_process', None)
            if proc is not None and proc.poll() is None and self._hud_command == command:
                return
            self._hud_process = subprocess.Popen(command, cwd=os.path.dirname(binary),
                                                 close_fds=True, env=session_env(result, self.s))
            self._hud_command = command

        def _on_started(self, result, mode, body=None):
            # Ask the HUD to follow only this successful game, before UEMM
            # handles its optional close-on-start action.
            try:
                self._party_start(result, mode)
            except OSError as exc:
                app.messagebox.showwarning('Party frames',
                    'The game started, but the party display could not open.\n' + str(exc),
                    parent=self.root)
            return super()._on_started(result, mode, body)

    return HellModeLauncher


def run():
    import exanima_coop_gui
    from exanima_coop_gui import app
    binary = sys.argv[1]
    if exanima_coop_gui.__version__ == '0.7.1':
        app.App = extend(app, binary)
    return app.main(sys.argv[2:])


if __name__ == '__main__':
    try:
        sys.exit(run() or 0)
    except Exception:
        from sitecustomize import _fatal
        _fatal(traceback.format_exc())
        sys.exit(1)
