export type EnvironmentType = 'Dev' | 'Staging' | 'Prod';
export type CommunicationType = 'REST' | 'gRPC' | 'Kafka' | 'RabbitMQ';
export type DependencyStatus = 'Active' | 'Deprecated' | 'Broken';

export interface ServiceEndpoint {
  endpointId: string;
  serviceId: string;
  path: string;
  httpMethod: string;
  schemaDefinition?: string;
  createdAt: string;
  updatedAt: string;
}

export interface MicroserviceNode {
  serviceId: string;
  name: string;
  description: string;
  ownerTeam: string;
  languageOrFramework: string;
  environment: EnvironmentType;
  createdAt: string;
  updatedAt: string;
  endpoints: ServiceEndpoint[];
}

export interface DependencyEdge {
  dependencyId: string;
  sourceServiceId: string;
  sourceServiceName: string;
  targetServiceId: string;
  targetServiceName: string;
  sourceEndpointId?: string;
  communicationType: CommunicationType;
  status: DependencyStatus;
  createdAt: string;
  updatedAt: string;
}

export interface TopologyGraph {
  nodes: MicroserviceNode[];
  edges: DependencyEdge[];
}

export interface CreateEndpointRequest {
  path: string;
  httpMethod: string;
  schemaDefinition?: string;
}

export interface CreateServiceRequest {
  serviceId?: string;
  name: string;
  description: string;
  ownerTeam: string;
  languageOrFramework: string;
  environment: EnvironmentType;
  endpoints?: CreateEndpointRequest[];
}

export interface CreateDependencyRequest {
  sourceServiceId: string;
  targetServiceId: string;
  sourceEndpointId?: string;
  communicationType: CommunicationType;
  status: DependencyStatus;
}

export interface ImpactedServiceNode {
  serviceId: string;
  name: string;
  ownerTeam: string;
  environment: EnvironmentType;
  depthFromSource: number;
  viaCommunicationType: string;
  dependencyId: string;
}

export interface DownstreamImpact {
  rootServiceId: string;
  rootServiceName: string;
  totalImpactedServices: number;
  impactedServices: ImpactedServiceNode[];
}

/**
 * Cytoscape.js Element definitions for strict typing
 */
export interface CytoscapeNodeData {
  id: string;
  label: string;
  ownerTeam: string;
  environment: EnvironmentType;
  languageOrFramework: string;
  endpointCount: number;
  isImpacted?: boolean;
  depth?: number;
}

export interface CytoscapeEdgeData {
  id: string;
  source: string;
  target: string;
  communicationType: CommunicationType;
  status: DependencyStatus;
  label: string;
}

export interface CytoscapeElementsDefinition {
  nodes: { data: CytoscapeNodeData }[];
  edges: { data: CytoscapeEdgeData }[];
}
