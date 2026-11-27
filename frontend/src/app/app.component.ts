import { Component, inject, OnInit, signal, ChangeDetectionStrategy } from '@angular/core';
import { CommonModule } from '@angular/common';
import { TopologyStore } from './state/topology.store';
import { TopologyViewerComponent } from './components/topology-viewer/topology-viewer.component';
import { ServiceDetailDrawerComponent } from './components/service-detail-drawer/service-detail-drawer.component';
import { DependencyManagerComponent } from './components/dependency-manager/dependency-manager.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [
    CommonModule,
    TopologyViewerComponent,
    ServiceDetailDrawerComponent,
    DependencyManagerComponent
  ],
  templateUrl: './app.component.html',
  styleUrls: ['./app.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class AppComponent implements OnInit {
  readonly store = inject(TopologyStore);
  readonly showManagerModal = signal<boolean>(false);

  ngOnInit(): void {
    this.store.loadTopology();
  }

  toggleManagerModal(): void {
    this.showManagerModal.update(v => !v);
  }

  refreshGraph(): void {
    this.store.loadTopology();
  }
}
