import { Injectable, computed, inject, signal } from '@angular/core';
import { TopologyService } from '../services/topology.service';
import {
  MicroserviceNode,
  DependencyEdge,
  DownstreamImpact,
  EnvironmentType,
  CreateServiceRequest,
  CreateDependencyRequest,
  CytoscapeElementsDefinition
} from '../core/models/topology.models';
import { firstValueFrom } from 'rxjs';

export type EnvironmentFilter = EnvironmentType | 'All';

@Injectable({
  providedIn: 'root'
})
export class TopologyStore {
  private readonly topologyService = inject(TopologyService);

  // Core State Signals
  readonly nodes = signal<MicroserviceNode[]>([]);
  readonly edges = signal<DependencyEdge[]>([]);
  readonly selectedNode = signal<MicroserviceNode | null>(null);
  readonly downstreamImpact = signal<DownstreamImpact | null>(null);
  readonly isLoading = signal<boolean>(false);
  readonly errorMessage = signal<string | null>(null);

  // Filter Signals
  readonly filterTeam = signal<string>('All');
  readonly filterEnvironment = signal<EnvironmentFilter>('All');
  readonly searchQuery = signal<string>('');

  // Computed Signals
  readonly uniqueTeams = computed(() => {
    const teams = new Set(this.nodes().map(n => n.ownerTeam));
    return ['All', ...Array.from(teams).sort()];
  });

  readonly filteredNodes = computed(() => {
    const query = this.searchQuery().trim().toLowerCase();
    const team = this.filterTeam();
    const env = this.filterEnvironment();

    return this.nodes().filter(node => {
      const matchesSearch = !query ||
        node.name.toLowerCase().includes(query) ||
        node.description.toLowerCase().includes(query) ||
        node.languageOrFramework.toLowerCase().includes(query);

      const matchesTeam = team === 'All' || node.ownerTeam === team;
      const matchesEnv = env === 'All' || node.environment === env;

      return matchesSearch && matchesTeam && matchesEnv;
    });
  });

  readonly filteredEdges = computed(() => {
    const visibleNodeIds = new Set(this.filteredNodes().map(n => n.serviceId));
    return this.edges().filter(e =>
      visibleNodeIds.has(e.sourceServiceId) && visibleNodeIds.has(e.targetServiceId)
    );
  });

  readonly cytoscapeElements = computed<CytoscapeElementsDefinition>(() => {
    return this.topologyService.transformToCytoscape(
      this.filteredNodes(),
      this.filteredEdges()
    );
  });

  readonly totalServicesCount = computed(() => this.nodes().length);
  readonly totalDependenciesCount = computed(() => this.edges().length);

  // Actions
  async loadTopology(): Promise<void> {
    this.isLoading.set(true);
    this.errorMessage.set(null);
    try {
      const graph = await firstValueFrom(this.topologyService.getTopology());
      this.nodes.set(graph.nodes);
      this.edges.set(graph.edges);
    } catch (err: unknown) {
      this.errorMessage.set(err instanceof Error ? err.message : 'Failed to load topology.');
    } finally {
      this.isLoading.set(false);
    }
  }

  async selectNode(node: MicroserviceNode | null): Promise<void> {
    this.selectedNode.set(node);
    if (!node) {
      this.downstreamImpact.set(null);
      return;
    }

    try {
      const impact = await firstValueFrom(this.topologyService.getImpactAnalysis(node.serviceId));
      this.downstreamImpact.set(impact);
    } catch (err: unknown) {
      console.error('Failed to load downstream impact:', err);
      this.downstreamImpact.set(null);
    }
  }

  clearSelectedNode(): void {
    this.selectedNode.set(null);
    this.downstreamImpact.set(null);
  }

  async registerService(request: CreateServiceRequest): Promise<MicroserviceNode> {
    this.isLoading.set(true);
    try {
      const created = await firstValueFrom(this.topologyService.registerService(request));
      await this.loadTopology();
      return created;
    } finally {
      this.isLoading.set(false);
    }
  }

  async connectDependency(request: CreateDependencyRequest): Promise<DependencyEdge> {
    this.isLoading.set(true);
    try {
      const created = await firstValueFrom(this.topologyService.connectDependency(request));
      await this.loadTopology();
      return created;
    } finally {
      this.isLoading.set(false);
    }
  }

  setFilterTeam(team: string): void {
    this.filterTeam.set(team);
  }

  setFilterEnvironment(env: EnvironmentFilter): void {
    this.filterEnvironment.set(env);
  }

  setSearchQuery(query: string): void {
    this.searchQuery.set(query);
  }
}
