import { Component, inject, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TopologyStore } from '../../state/topology.store';

@Component({
  selector: 'app-service-detail-drawer',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './service-detail-drawer.component.html',
  styleUrls: ['./service-detail-drawer.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class ServiceDetailDrawerComponent {
  readonly store = inject(TopologyStore);

  closeDrawer(): void {
    this.store.clearSelectedNode();
  }
}
