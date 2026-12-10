import {
  ChangeDetectionStrategy,
  Component,
  inject
} from '@angular/core';

import { ThemeService } from '../../../core/services/theme.service';
import { ThemePreference } from '../../../core/models/theme.model';

@Component({
  selector: 'app-theme-switcher',
  imports: [],
  templateUrl: './theme-switcher.html',
  styleUrl: './theme-switcher.scss',
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ThemeSwitcher {
  protected readonly themeService = inject(ThemeService);

  protected setTheme(preference: ThemePreference): void {
    this.themeService.setPreference(preference);
  }
}
