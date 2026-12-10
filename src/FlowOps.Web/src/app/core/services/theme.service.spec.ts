import { TestBed } from '@angular/core/testing';
import {
  afterEach,
  beforeEach,
  describe,
  expect,
  it,
  vi
} from 'vitest';

import { ThemeService } from './theme.service';

describe('ThemeService', () => {
  const storageKey = 'flowops-theme';

  let mediaQuery: MediaQueryList;

  function mockSystemTheme(isDark: boolean): void {
    mediaQuery = {
      matches: isDark,
      media: '(prefers-color-scheme: dark)',
      onchange: null,
      addListener: vi.fn(),
      removeListener: vi.fn(),
      addEventListener: vi.fn(),
      removeEventListener: vi.fn(),
      dispatchEvent: vi.fn()
    };

    vi.stubGlobal(
      'matchMedia',
      vi.fn().mockReturnValue(mediaQuery)
    );
  }

  function createService(): ThemeService {
    const service = TestBed.inject(ThemeService);
    TestBed.tick();

    return service;
  }

  function simulateSystemThemeChange(isDark: boolean): void {
    const listener = vi.mocked(
      mediaQuery.addEventListener
    ).mock.calls.find(
      ([eventName]) => eventName === 'change'
    )?.[1] as (event: MediaQueryListEvent) => void;

    expect(listener).toBeDefined();

    listener({
      matches: isDark,
      media: '(prefers-color-scheme: dark)'
    } as MediaQueryListEvent);

    TestBed.tick();
  }

  beforeEach(() => {
    localStorage.removeItem(storageKey);

    mockSystemTheme(false);

    TestBed.configureTestingModule({});
  });

  afterEach(() => {
    TestBed.resetTestingModule();

    localStorage.removeItem(storageKey);
    document.documentElement.removeAttribute('data-theme');

    vi.unstubAllGlobals();
    vi.restoreAllMocks();
  });

  it('should create the service', () => {
    const service = createService();

    expect(service).toBeTruthy();
  });

  it('should use system preference by default', () => {
    const service = createService();

    expect(service.preference()).toBe('system');
  });

  it('should resolve system light theme', () => {
    const service = createService();

    expect(service.theme()).toBe('light');
    expect(service.isDark()).toBe(false);
  });

  it('should resolve system dark theme', () => {
    mockSystemTheme(true);

    const service = createService();

    expect(service.theme()).toBe('dark');
    expect(service.isDark()).toBe(true);
  });

  it('should allow selecting dark theme', () => {
    const service = createService();

    service.setPreference('dark');

    expect(service.preference()).toBe('dark');
    expect(service.theme()).toBe('dark');
    expect(service.isDark()).toBe(true);
  });

  it('should allow selecting light theme', () => {
    mockSystemTheme(true);

    const service = createService();

    service.setPreference('light');

    expect(service.preference()).toBe('light');
    expect(service.theme()).toBe('light');
    expect(service.isDark()).toBe(false);
  });

  it('should toggle from light to dark', () => {
    const service = createService();

    service.setPreference('light');
    service.toggleTheme();

    expect(service.theme()).toBe('dark');
  });

  it('should toggle from dark to light', () => {
    const service = createService();

    service.setPreference('dark');
    service.toggleTheme();

    expect(service.theme()).toBe('light');
  });

  it('should persist the selected theme preference', () => {
    const service = createService();

    service.setPreference('dark');
    TestBed.tick();

    expect(localStorage.getItem(storageKey)).toBe('dark');
  });

  it('should restore a saved theme preference', () => {
    localStorage.setItem(storageKey, 'dark');

    const service = createService();

    expect(service.preference()).toBe('dark');
    expect(service.theme()).toBe('dark');
  });

  it('should ignore an invalid stored preference', () => {
    localStorage.setItem(storageKey, 'invalid-theme');

    const service = createService();

    expect(service.preference()).toBe('system');
    expect(service.theme()).toBe('light');
  });

  it('should follow the system theme when selected', () => {
    mockSystemTheme(true);

    const service = createService();

    service.setPreference('light');
    service.setPreference('system');

    expect(service.preference()).toBe('system');
    expect(service.theme()).toBe('dark');
  });

  it('should apply the selected theme to the document', () => {
    const service = createService();

    service.setPreference('dark');
    TestBed.tick();

    expect(
      document.documentElement.getAttribute('data-theme')
    ).toBe('dark');
  });

  it('should update the theme when the system changes to dark', () => {
    const service = createService();

    expect(service.theme()).toBe('light');

    simulateSystemThemeChange(true);

    expect(service.preference()).toBe('system');
    expect(service.theme()).toBe('dark');
    expect(service.isDark()).toBe(true);

    expect(
      document.documentElement.getAttribute('data-theme')
    ).toBe('dark');
  });

  it('should update the theme when the system changes to light', () => {
    mockSystemTheme(true);

    const service = createService();

    expect(service.theme()).toBe('dark');

    simulateSystemThemeChange(false);

    expect(service.preference()).toBe('system');
    expect(service.theme()).toBe('light');
    expect(service.isDark()).toBe(false);

    expect(
      document.documentElement.getAttribute('data-theme')
    ).toBe('light');
  });

  it('should preserve manual light preference when the system changes', () => {
    const service = createService();

    service.setPreference('light');

    simulateSystemThemeChange(true);

    expect(service.preference()).toBe('light');
    expect(service.theme()).toBe('light');
    expect(service.isDark()).toBe(false);
  });

  it('should preserve manual dark preference when the system changes', () => {
    mockSystemTheme(true);

    const service = createService();

    service.setPreference('dark');

    simulateSystemThemeChange(false);

    expect(service.preference()).toBe('dark');
    expect(service.theme()).toBe('dark');
    expect(service.isDark()).toBe(true);
  });

  it('should remove the system theme listener when destroyed', () => {
    createService();

    expect(mediaQuery.addEventListener).toHaveBeenCalledWith(
      'change',
      expect.any(Function)
    );

    const listener = vi.mocked(
      mediaQuery.addEventListener
    ).mock.calls.find(
      ([eventName]) => eventName === 'change'
    )?.[1];

    TestBed.resetTestingModule();

    expect(mediaQuery.removeEventListener).toHaveBeenCalledWith(
      'change',
      listener
    );
  });
});
