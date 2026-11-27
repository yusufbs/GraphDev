import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import {
  TopologyGraph,
  MicroserviceNode,
  DependencyEdge,
  CreateServiceRequest,
  CreateDependencyRequest,
  DownstreamImpact,
  CytoscapeElementsDefinition
} from '../core/models/topology.models';

@Injectable({
  providedIn: 'root'
})
export class TopologyService {
  private readonly http = inject(HttpClient);
  private readonly baseUrl = 'http://localhost:5000/api/v1';

  /**
   * Fetches the complete architectural topology graph.
   */
  getTopology(): Observable<TopologyGraph> {
    return this.http.get<TopologyGraph>(`${this.baseUrl}/topology`);
  }

  /**
   * Registers a new microservice or updates an existing node.
   */
  registerService(payload: CreateServiceRequest): Observable<MicroserviceNode> {
    return this.http.post<MicroserviceNode>(`${this.baseUrl}/services`, payload);
  }

  /**
   * Establishes a dependency edge between two services.
   */
  connectDependency(payload: CreateDependencyRequest): Observable<DependencyEdge> {
    return this.http.post<DependencyEdge>(`${this.baseUrl}/dependencies`, payload);
  }

  /**
   * Recursively fetches downstream blast radius impact if a service fails.
   */
  getImpactAnalysis(serviceId: string): Observable<DownstreamImpact> {
    return this.http.get<DownstreamImpact>(`${this.baseUrl}/services/${serviceId}/impact-analysis`);
  }

  /**
   * Pure transformation function: maps backend domain entities into Cytoscape-compatible elements.
   * Enables clean visual rendering with Cytoscape.js canvas engines.
   */
  transformToCytoscape(nodes: MicroserviceNode[], edges: DependencyEdge[]): CytoscapeElementsDefinition {
    const nodeIds = new Set(nodes.map(n => n.serviceId));

    const cyNodes = nodes.map(n => ({
      data: {
        id: n.serviceId,
        label: n.name,
        ownerTeam: n.ownerTeam,
        environment: n.environment,
        languageOrFramework: n.languageOrFramework,
        endpointCount: n.endpoints?.length ?? 0
      }
    }));

    // Filter edges to only those connecting existing/rendered nodes
    const cyEdges = edges
      .filter(e => nodeIds.has(e.sourceServiceId) && nodeIds.has(e.targetServiceId))
      .map(e => ({
        data: {
          id: e.dependencyId,
          source: e.sourceServiceId,
          target: e.targetServiceId,
          communicationType: e.communicationType,
          status: e.status,
          label: `${e.communicationType} (${e.status})`
        }
      }));

    return {
      nodes: cyNodes,
      edges: cyEdges
    };
  }
}
