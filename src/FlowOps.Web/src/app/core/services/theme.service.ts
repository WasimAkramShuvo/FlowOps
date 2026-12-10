import { DOCUMENT } from '@angular/common';
import {
  computed,
  DestroyRef,
  effect,
  inject,
  Injectable,
  signal
} from '@angular/core';

import {
  Theme,
  ThemePreference
} from '../models/theme.model';

@Injectable({
  providedIn: 'root'
})
export class ThemeService {
  private readonly document = inject(DOCUMENT);
  private readonly destroyRef = inject(DestroyRef);

  private readonly storageKey = 'flowops-theme';

  private readonly browserWindow =
    this.document.defaultView;

  private readonly mediaQuery =
    this.browserWindow?.matchMedia?.(
      '(prefers-color-scheme: dark)'
    );

  private readonly preferenceState =
    signal<ThemePreference>(this.loadPreference());

  private readonly systemTheme = signal<Theme>(
    this.mediaQuery?.matches ? 'dark' : 'light'
  );

  readonly preference = this.preferenceState.asReadonly();

  readonly theme = computed<Theme>(() => {
    const preference = this.preferenceState();

    return preference === 'system'
      ? this.systemTheme()
      : preference;
  });

  readonly isDark = computed(
    () => this.theme() === 'dark'
  );

  constructor() {
    effect(() => {
      this.document.documentElement.setAttribute(
        'data-theme',
        this.theme()
      );
    });

    const onSystemThemeChange = (
      event: MediaQueryListEvent
    ): void => {
      this.systemTheme.set(
        event.matches ? 'dark' : 'light'
      );
    };

    this.mediaQuery?.addEventListener(
      'change',
      onSystemThemeChange
    );

    this.destroyRef.onDestroy(() => {
      this.mediaQuery?.removeEventListener(
        'change',
        onSystemThemeChange
      );
    });
  }

  setPreference(preference: ThemePreference): void {
    this.preferenceState.set(preference);

    try {
      this.browserWindow?.localStorage.setItem(
        this.storageKey,
        preference
      );
    } catch {
      // Theme switching remains available
      // when browser storage is unavailable.
    }
  }

  toggleTheme(): void {
    this.setPreference(
      this.isDark() ? 'light' : 'dark'
    );
  }

  private loadPreference(): ThemePreference {
    try {
      const stored =
        this.browserWindow?.localStorage.getItem(
          this.storageKey
        );

      if (
        stored === 'light' ||
        stored === 'dark' ||
        stored === 'system'
      ) {
        return stored;
      }
    } catch {
      // Fall back to the system preference.
    }

    return 'system';
  }
}
