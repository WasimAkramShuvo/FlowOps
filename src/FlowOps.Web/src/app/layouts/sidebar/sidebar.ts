import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';
import { NgTemplateOutlet } from '@angular/common';

interface NavigationItem {
  label: string;
  route: string;
  icon: string;
  available: boolean;
}

@Component({
  selector: 'app-sidebar',
  imports: [RouterLink, RouterLinkActive, NgTemplateOutlet],
  templateUrl: './sidebar.html',
  styleUrl: './sidebar.scss'
})
export class Sidebar {
  protected readonly workspaceItems: NavigationItem[] = [
    {
      label: 'Overview',
      route: '/dashboard',
      icon: 'dashboard',
      available: true
    },
    {
      label: 'Work Items',
      route: '/work-items',
      icon: 'work-items',
      available: false
    },
    {
      label: 'My Work',
      route: '/my-work',
      icon: 'my-work',
      available: false
    }
  ];

  protected readonly administrationItems: NavigationItem[] = [
    {
      label: 'Users',
      route: '/users',
      icon: 'users',
      available: false
    },
    {
      label: 'Recycle Bin',
      route: '/recycle-bin',
      icon: 'recycle-bin',
      available: false
    }
  ];
}
