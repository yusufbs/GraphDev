import { TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting, HttpTestingController } from '@angular/common/http/testing';
import { TopologyService } from './topology.service';
import { MicroserviceNode, DependencyEdge, TopologyGraph } from '../core/models/topology.models';

describe('TopologyService', () => {
  let service: TopologyService;
  let httpMock: HttpTestingController;

  const mockNodes: MicroserviceNode[] = [
    {
      serviceId: 'svc-1',
      name: 'AuthService',
      description: 'Authentication Service',
      ownerTeam: 'SecurityTeam',
      languageOrFramework: 'Go',
      environment: 'Prod',
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z',
      endpoints: [
        {
          endpointId: 'ep-1',
          serviceId: 'svc-1',
          path: '/api/v1/auth/token',
          httpMethod: 'POST',
          schemaDefinition: '{}',
          createdAt: '2026-01-01T00:00:00Z',
          updatedAt: '2026-01-01T00:00:00Z'
        }
      ]
    },
    {
      serviceId: 'svc-2',
      name: 'OrderService',
      description: 'Orders Processing',
      ownerTeam: 'CheckoutTeam',
      languageOrFramework: '.NET 10',
      environment: 'Prod',
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z',
      endpoints: []
    }
  ];

  const mockEdges: DependencyEdge[] = [
    {
      dependencyId: 'dep-1',
      sourceServiceId: 'svc-2',
      sourceServiceName: 'OrderService',
      targetServiceId: 'svc-1',
      targetServiceName: 'AuthService',
      communicationType: 'REST',
      status: 'Active',
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z'
    }
  ];

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [
        TopologyService,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    });

    service = TestBed.inject(TopologyService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });

  it('transformToCytoscape should correctly transform backend DTOs to Cytoscape graph elements', () => {
    const cyElements = service.transformToCytoscape(mockNodes, mockEdges);

    // Verify nodes transformation
    expect(cyElements.nodes.length).toBe(2);
    expect(cyElements.nodes[0].data).toEqual({
      id: 'svc-1',
      label: 'AuthService',
      ownerTeam: 'SecurityTeam',
      environment: 'Prod',
      languageOrFramework: 'Go',
      endpointCount: 1
    });

    // Verify edges transformation
    expect(cyElements.edges.length).toBe(1);
    expect(cyElements.edges[0].data).toEqual({
      id: 'dep-1',
      source: 'svc-2',
      target: 'svc-1',
      communicationType: 'REST',
      status: 'Active',
      label: 'REST (Active)'
    });
  });

  it('transformToCytoscape should filter out orphan edges referencing non-existent nodes', () => {
    const orphanEdge: DependencyEdge = {
      dependencyId: 'orphan-1',
      sourceServiceId: 'svc-nonexistent',
      sourceServiceName: 'GhostService',
      targetServiceId: 'svc-1',
      targetServiceName: 'AuthService',
      communicationType: 'gRPC',
      status: 'Active',
      createdAt: '2026-01-01T00:00:00Z',
      updatedAt: '2026-01-01T00:00:00Z'
    };

    const cyElements = service.transformToCytoscape(mockNodes, [orphanEdge]);
    expect(cyElements.edges.length).toBe(0);
  });

  it('getTopology should perform GET request to /api/v1/topology', () => {
    const mockGraph: TopologyGraph = { nodes: mockNodes, edges: mockEdges };

    service.getTopology().subscribe(graph => {
      expect(graph.nodes.length).toBe(2);
      expect(graph.edges.length).toBe(1);
    });

    const req = httpMock.expectOne('http://localhost:5000/api/v1/topology');
    expect(req.request.method).toBe('GET');
    req.flush(mockGraph);
  });
});
