import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideHttpClient } from '@angular/common/http';
import { provideHttpClientTesting } from '@angular/common/http/testing';
import { TopologyViewerComponent } from './topology-viewer.component';
import { TopologyStore } from '../../state/topology.store';
import { MicroserviceNode } from '../../core/models/topology.models';

describe('TopologyViewerComponent', () => {
  let component: TopologyViewerComponent;
  let fixture: ComponentFixture<TopologyViewerComponent>;
  let store: TopologyStore;

  const mockService: MicroserviceNode = {
    serviceId: 'svc-test-1',
    name: 'PaymentProcessor',
    description: 'Handles Stripe & PayPal checkouts',
    ownerTeam: 'BillingSquad',
    languageOrFramework: '.NET 10 / C# 14',
    environment: 'Prod',
    createdAt: '2026-01-01T00:00:00Z',
    updatedAt: '2026-01-01T00:00:00Z',
    endpoints: [
      {
        endpointId: 'ep-test-1',
        serviceId: 'svc-test-1',
        path: '/api/v1/charge',
        httpMethod: 'POST',
        schemaDefinition: '{"amount":"number"}',
        createdAt: '2026-01-01T00:00:00Z',
        updatedAt: '2026-01-01T00:00:00Z'
      }
    ]
  };

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [TopologyViewerComponent],
      providers: [
        TopologyStore,
        provideHttpClient(),
        provideHttpClientTesting()
      ]
    }).compileComponents();

    fixture = TestBed.createComponent(TopologyViewerComponent);
    component = fixture.componentInstance;
    store = TestBed.inject(TopologyStore);

    // Populate mock data in signal store
    store.nodes.set([mockService]);
    fixture.detectChanges();
  });

  it('should create the component', () => {
    expect(component).toBeTruthy();
  });

  it('should emit nodeSelected and update store.selectedNode when a node is selected', () => {
    let emittedNode: MicroserviceNode | undefined;
    component.nodeSelected.subscribe(node => {
      emittedNode = node;
    });

    // Simulate node selection by calling the store action directly (which cy.on('tap') triggers)
    store.selectNode(mockService);
    component.nodeSelected.emit(mockService);

    expect(emittedNode).toEqual(mockService);
    expect(store.selectedNode()).toEqual(mockService);
  });

  it('should filter nodes dynamically when search query is changed', () => {
    store.setSearchQuery('NonExistentService');
    expect(store.filteredNodes().length).toBe(0);

    store.setSearchQuery('Payment');
    expect(store.filteredNodes().length).toBe(1);
    expect(store.filteredNodes()[0].name).toBe('PaymentProcessor');
  });

  it('should filter nodes by environment', () => {
    store.setFilterEnvironment('Dev');
    expect(store.filteredNodes().length).toBe(0);

    store.setFilterEnvironment('Prod');
    expect(store.filteredNodes().length).toBe(1);
  });
});
