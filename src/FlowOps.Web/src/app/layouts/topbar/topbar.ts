import {
  ChangeDetectionStrategy,
  Component,
  computed,
  inject
} from '@angular/core';

import {
  NavigationEnd,
  Router
} from '@angular/router';

import { toSignal } from '@angular/core/rxjs-interop';
import { filter, map } from 'rxjs';

import {
  ThemeSwitcher
} from '../../shared/components/theme-switcher/theme-switcher';

@Component({
  selector: 'app-topbar',
  imports: [ThemeSwitcher],
  templateUrl: './topbar.html',
  styleUrl: './topbar.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class Topbar {
  private readonly router = inject(Router);

  private readonly currentUrl = toSignal(
    this.router.events.pipe(
      filter(
        (event): event is NavigationEnd =>
          event instanceof NavigationEnd
      ),
      map(event => event.urlAfterRedirects)
    ),
    {
      initialValue: this.router.url
    }
  );

  private readonly pageTitles: Record<string, string> = {
    dashboard: 'Overview',
    'work-items': 'Work Items',
    'my-work': 'My Work',
    users: 'Users',
    'recycle-bin': 'Recycle Bin'
  };

  protected readonly pageTitle = computed(() => {
    const path = this.currentUrl()
      .split(/[?#]/)[0]
      .split('/')
      .filter(Boolean)[0];

    return this.pageTitles[path] ?? 'Overview';
  });
}
