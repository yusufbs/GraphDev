import {
  Component,
  ElementRef,
  ViewChild,
  OnInit,
  OnDestroy,
  effect,
  inject,
  output,
  ChangeDetectionStrategy
} from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import cytoscape, { Core, EventObject } from 'cytoscape';
import { TopologyStore, EnvironmentFilter } from '../../state/topology.store';
import { MicroserviceNode, CytoscapeNodeData } from '../../core/models/topology.models';

@Component({
  selector: 'app-topology-viewer',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './topology-viewer.component.html',
  styleUrls: ['./topology-viewer.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush
})
export class TopologyViewerComponent implements OnInit, OnDestroy {
  readonly store = inject(TopologyStore);

  @ViewChild('cyContainer', { static: true })
  cyContainerRef!: ElementRef<HTMLDivElement>;

  /** Emitted whenever an engineer clicks a node in the graph */
  readonly nodeSelected = output<MicroserviceNode>();

  private cyInstance: Core | null = null;

  constructor() {
    // Effect that synchronizes the Cytoscape graph canvas whenever filtered elements update
    effect(() => {
      const elements = this.store.cytoscapeElements();
      if (this.cyInstance) {
        this.renderGraph(elements);
      }
    });

    // Effect that highlights impacted nodes when downstream blast radius changes
    effect(() => {
      const impact = this.store.downstreamImpact();
      if (this.cyInstance && impact) {
        this.highlightImpactedNodes(impact.impactedServices.map(s => s.serviceId));
      } else if (this.cyInstance) {
        this.clearHighlights();
      }
    });
  }

  ngOnInit(): void {
    this.initCytoscape();
  }

  ngOnDestroy(): void {
    if (this.cyInstance) {
      this.cyInstance.destroy();
      this.cyInstance = null;
    }
  }

  private initCytoscape(): void {
    const container = this.cyContainerRef.nativeElement;

    this.cyInstance = cytoscape({
      container,
      elements: [],
      style: [
        {
          selector: 'node',
          style: {
            'label': 'data(label)',
            'color': '#f8fafc',
            'font-family': 'Inter, system-ui, sans-serif',
            'font-size': '12px',
            'font-weight': 600,
            'text-valign': 'center',
            'text-halign': 'center',
            'width': '85px',
            'height': '85px',
            'shape': 'roundrectangle',
            'border-width': 2,
            'border-color': '#475569',
            'background-color': '#1e293b',
            'text-wrap': 'wrap',
            'text-max-width': '75px',
            'transition-property': 'background-color, border-color, border-width, box-shadow',
            'transition-duration': 0.25
          }
        },
        {
          selector: 'node[environment = "Prod"]',
          style: {
            'background-color': '#064e3b',
            'border-color': '#10b981'
          }
        },
        {
          selector: 'node[environment = "Staging"]',
          style: {
            'background-color': '#78350f',
            'border-color': '#f59e0b'
          }
        },
        {
          selector: 'node[environment = "Dev"]',
          style: {
            'background-color': '#1e3a8a',
            'border-color': '#3b82f6'
          }
        },
        {
          selector: 'node.highlight-impact',
          style: {
            'background-color': '#7f1d1d !important',
            'border-color': '#ef4444 !important',
            'border-width': 4,
            'underlay-color': '#ef4444', 'underlay-padding': '5px', 'underlay-opacity': 0.4
          }
        },
        {
          selector: 'node:selected',
          style: {
            'border-color': '#38bdf8',
            'border-width': 4
          }
        },
        {
          selector: 'edge',
          style: {
            'width': 2.5,
            'line-color': '#64748b',
            'target-arrow-color': '#64748b',
            'target-arrow-shape': 'triangle',
            'curve-style': 'bezier',
            'arrow-scale': 1.2,
            'label': 'data(label)',
            'font-size': '10px',
            'font-weight': 500,
            'text-rotation': 'autorotate',
            'text-background-opacity': 0.85,
            'text-background-color': '#0f172a',
            'text-background-padding': '3px',
            'text-background-shape': 'roundrectangle',
            'color': '#cbd5e1'
          }
        },
        {
          selector: 'edge[communicationType = "Kafka"]',
          style: {
            'line-style': 'dashed',
            'line-color': '#a855f7',
            'target-arrow-color': '#a855f7'
          }
        },
        {
          selector: 'edge[communicationType = "gRPC"]',
          style: {
            'line-color': '#06b6d4',
            'target-arrow-color': '#06b6d4'
          }
        },
        {
          selector: 'edge[status = "Broken"]',
          style: {
            'line-color': '#ef4444',
            'target-arrow-color': '#ef4444',
            'line-style': 'dotted',
            'width': 3
          }
        }
      ],
      layout: {
        name: 'breadthfirst',
        directed: true,
        padding: 40,
        spacingFactor: 1.5
      }
    });

    // Event listener: Node tap / click
    this.cyInstance.on('tap', 'node', (evt: EventObject) => {
      const nodeData = evt.target.data() as CytoscapeNodeData;
      const microservice = this.store.nodes().find(n => n.serviceId === nodeData.id);
      if (microservice) {
        this.store.selectNode(microservice);
        this.nodeSelected.emit(microservice);
      }
    });

    // Event listener: Background tap clears selection
    this.cyInstance.on('tap', (evt: EventObject) => {
      if (evt.target === this.cyInstance) {
        this.store.clearSelectedNode();
      }
    });

    // Initial render
    this.renderGraph(this.store.cytoscapeElements());
  }

  private renderGraph(elements: cytoscape.ElementsDefinition): void {
    if (!this.cyInstance) return;

    this.cyInstance.elements().remove();
    this.cyInstance.add(elements);

    // Apply layout
    const layout = this.cyInstance.layout({
      name: 'breadthfirst',
      directed: true,
      padding: 50,
      spacingFactor: 1.4,
      animate: true,
      animationDuration: 400
    });
    layout.run();
  }

  private highlightImpactedNodes(serviceIds: string[]): void {
    if (!this.cyInstance) return;
    this.clearHighlights();

    for (const id of serviceIds) {
      this.cyInstance.$(`node#${id}`).addClass('highlight-impact');
    }
  }

  private clearHighlights(): void {
    if (!this.cyInstance) return;
    this.cyInstance.$('node').removeClass('highlight-impact');
  }

  onSearchChange(event: Event): void {
    const value = (event.target as HTMLInputElement).value;
    this.store.setSearchQuery(value);
  }

  onTeamFilterChange(team: string): void {
    this.store.setFilterTeam(team);
  }

  onEnvironmentFilterChange(env: EnvironmentFilter): void {
    this.store.setFilterEnvironment(env);
  }

  fitGraph(): void {
    this.cyInstance?.fit(undefined, 40);
  }

  resetZoom(): void {
    this.cyInstance?.zoom(1);
    this.cyInstance?.center();
  }
}

