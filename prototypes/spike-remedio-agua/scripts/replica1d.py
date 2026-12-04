# SPIKE — NO PARA PRODUCCIÓN / Pregunta: S-7f, réplica 1D del núcleo (¿la oscilación es de los enteros?) / Fecha: 2026-12-03
# 1D closed pond, 20 cells of 2 m, 0.7 m deep, 1 cm bump; core of sim/Solver.cs (local inertial, semi-implicit friction,
# integer moves with remainder) with and without integers, unit size, theta. Prints max |eta - mean| (mm) after 5 steps of 60 s.
import sys
g=9.81; dx=2.0; N=20; h0=0.7
def run(integer, unit=1e-4, theta=1.0, n=0.035, dt=60/286, steps=286*5):
    area=4.0
    V=[h0*area/unit]*N; V[10]+=0.01*area/unit
    if integer: V=[int(round(v)) for v in V]
    q=[0.0]*(N-1); rem=[0.0]*(N-1)
    for k in range(steps):
        eta=[v*unit/area for v in V]; qo=q[:]
        mv=[0]*(N-1)
        for f in range(N-1):
            ho=max(eta[f],eta[f+1]); S=(eta[f+1]-eta[f])/dx
            avg=0.5*((qo[f-1] if f>0 else qo[f])+(qo[f+1] if f+1<N-1 else qo[f]))
            num=theta*qo[f]+(1-theta)*avg-g*ho*dt*S
            q[f]=num/(1+g*dt*n*n*abs(qo[f])/ho**(7/3))
            flux=q[f]*dx
            if integer:
                tot=rem[f]+flux*dt/unit; m=int(tot); rem[f]=tot-m; mv[f]=m
            else: mv[f]=flux*dt/unit
        for f in range(N-1): V[f]-=mv[f]; V[f+1]+=mv[f]
    eta=[v*unit/area for v in V]; mean=sum(eta)/N
    return max(abs(e-mean) for e in eta)*1000
for lab,kw in [("float",dict(integer=False)),("int 0.1L",dict(integer=True)),("int 0.001L",dict(integer=True,unit=1e-6)),
               ("int 10L",dict(integer=True,unit=1e-2)),("int 0.1L theta0.9",dict(integer=True,theta=0.9)),("float theta0.9",dict(integer=False,theta=0.9)),
               ("int 0.1L dt/2",dict(integer=True,dt=30/286,steps=572*5))]:
    print(f"{lab}: {run(**kw):.3f} mm")
