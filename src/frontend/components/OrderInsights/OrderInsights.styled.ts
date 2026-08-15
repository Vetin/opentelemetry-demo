// Copyright The OpenTelemetry Authors
// SPDX-License-Identifier: Apache-2.0

import styled from 'styled-components';

export const Card = styled.section`
  padding: 20px;
  border: 1px solid ${({ theme }) => theme.colors.lightBorderGray};
  border-radius: 8px;
  background-color: ${({ theme }) => theme.colors.backgroundGray};

  ${({ theme }) => theme.breakpoints.desktop} {
    grid-area: insights;
  }
`;

export const Title = styled.h4`
  margin: 0 0 8px;
  font-size: ${({ theme }) => theme.sizes.mLarge};
  color: ${({ theme }) => theme.colors.textGray};
`;

export const Message = styled.p`
  margin: 0;
  color: ${({ theme }) => theme.colors.textLightGray};
`;
